"""Records the lines of the cinematics with Qwen3-TTS (Apache 2.0).

Every voice is invented from a description, never copied from a person. First each character gets one
reference recording (design), and then all the lines are said with that same voice (lines).

    python make_voices.py design [voice ...]
    python make_voices.py lines [Spanish|English] [voice ...]

It needs the packages qwen-tts, soundfile and imageio-ffmpeg. The recordings go to Resources/Voices, and
their names match Speech.NameOf in the game, so a line that already has a recording is not repeated.
"""
import json
import os
import re
import subprocess
import sys
import time

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROJECT = os.path.join(ROOT, "Assets", "_Project")
CAST = json.load(open(os.path.join(ROOT, "Tools", "voices.json"), encoding="utf-8"))
WORK = os.environ.get("VOICES_WORK", os.path.join(ROOT, "Temp", "voices"))
MODEL = "Qwen/Qwen3-TTS-12Hz-1.7B-"


def name_of(voice, text):
    """The same hash as Speech.NameOf."""
    value = 2166136261
    for part in (voice + "|" + text).encode("utf-8"):
        value = ((value ^ part) * 16777619) & 0xFFFFFFFF
    return f"{value:08x}"


def translations():
    with open(os.path.join(PROJECT, "Resources", "English.txt"), encoding="utf-8") as file:
        return dict(line.rstrip("\r\n").split("\t", 1) for line in file if "\t" in line and line[0] != "#")


def cinema_lines():
    """Voice and Spanish text of everything said in the cinematics."""
    with open(os.path.join(PROJECT, "Scripts", "Gameplay", "Cinema", "CinemaScripts.cs"), encoding="utf-8") as file:
        code = file.read()
    found = []
    for who, text in re.findall(r'\b(Thought|Teo|Tenaza|Patrona|Chispa|Obando)\(Words\.Of\("([^"]+)"\)\)', code):
        voice = {"Thought": "Teo", "Patrona": "La Patrona", "Obando": "Sargento Obando"}.get(who, who)
        found.append((voice, text))
    found += re.findall(r'new CinemaLine\("([^"]+)", Words\.Of\("[^"]+"\), Words\.Of\("([^"]+)"\)\)', code)
    return list(dict.fromkeys(found))


def load(kind):
    import torch
    from qwen_tts import Qwen3TTSModel
    if torch.cuda.is_available():
        return Qwen3TTSModel.from_pretrained(MODEL + kind, device_map="cuda:0", dtype=torch.bfloat16)
    model = Qwen3TTSModel.from_pretrained(MODEL + kind, device_map="cpu", dtype=torch.bfloat16)
    shrink(model.model)
    return model


def shrink(model):
    """Without a graphics card, the big layers go to 8 bits: half the memory and several times faster."""
    import gc
    import torch
    from torch.ao.nn.quantized.dynamic import Linear
    from torch.ao.quantization import per_channel_dynamic_qconfig

    class PerToken(torch.nn.Module):
        """One scale for a whole sentence ruins the speech, because a few tokens are huge. Each token gets its own."""

        def __init__(self, layer):
            super().__init__()
            self.layer = layer

        def forward(self, x):
            rows = x.reshape(-1, x.shape[-1]).float()
            out = self.layer(rows) if len(rows) == 1 else torch.cat([self.layer(row) for row in rows.split(1)])
            return out.reshape(*x.shape[:-1], -1)

    for parent_name, parent in list(model.named_modules()):
        if ".layers." not in "." + parent_name + ".":
            continue
        for name, layer in list(parent.named_children()):
            if type(layer) is not torch.nn.Linear:
                continue
            layer.float()
            layer.qconfig = per_channel_dynamic_qconfig
            setattr(parent, name, PerToken(Linear.from_float(layer)))
    model.float()
    codec = getattr(getattr(model, "speech_tokenizer", None), "model", None)
    if codec is not None:
        codec.float()
    gc.collect()


def take(say, text):
    """Sometimes the model does not stop talking. Those takes are repeated."""
    longest = len(text) / 8 + 3
    for attempt in range(4):
        sound, rate = say(max_new_tokens=int(longest * 12.5) + 1)
        seconds = len(sound[0]) / rate
        if seconds < longest - 0.3:
            return sound[0], rate
        print("AGAIN", round(seconds, 1), "s", text, flush=True)
    raise RuntimeError("No good take of: " + text)


def reference(voice):
    return os.path.join(WORK, CAST[voice]["file"] + ".wav")


def design(voices):
    import soundfile
    os.makedirs(WORK, exist_ok=True)
    model = load("VoiceDesign")
    for voice in voices:
        start = time.time()
        cast = CAST[voice]
        instruct = CAST["_accent"] + " " + cast["description"]
        sound, rate = take(lambda **limit: model.generate_voice_design(text=cast["sample"], language="Spanish", instruct=instruct, **limit), cast["sample"])
        soundfile.write(reference(voice), sound, rate)
        print("DESIGN", voice, round(len(sound) / rate, 1), "s in", round(time.time() - start), "s", flush=True)


def lines(language, voices):
    import imageio_ffmpeg
    import soundfile
    english = translations()
    folder = os.path.join(PROJECT, "Resources", "Voices", language)
    os.makedirs(folder, exist_ok=True)
    os.makedirs(WORK, exist_ok=True)
    model, prompts = None, {}
    for voice, spanish in cinema_lines():
        if voice not in voices:
            continue
        text = spanish if language == "Spanish" else english[spanish]
        target = os.path.join(folder, name_of(voice, text) + ".ogg")
        if os.path.exists(target):
            continue
        model = model or load("Base")
        if voice not in prompts:
            prompts[voice] = model.create_voice_clone_prompt(ref_audio=reference(voice), ref_text=CAST[voice]["sample"])
        start = time.time()
        sound, rate = take(lambda **limit: model.generate_voice_clone(text=text, language=language, voice_clone_prompt=prompts[voice], **limit), text)
        raw = os.path.join(WORK, f"{language}-{name_of(voice, text)}.wav")
        soundfile.write(raw, sound, rate)
        # Little silence at the ends, without eating the last syllable, and everybody at the same loudness.
        trim = "silenceremove=start_periods=1:start_threshold=-60dB:start_silence=0.12"
        effects = f"{trim},areverse,{trim},areverse,loudnorm=I=-18:TP=-2:LRA=11,afade=t=in:d=0.02"
        subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-loglevel", "error", "-i", raw, "-af", effects, "-ar", "32000", "-ac", "1",
                        "-c:a", "libvorbis", "-q:a", "4", target], check=True)
        print("LINE", voice, round(len(sound) / rate, 1), "s in", round(time.time() - start), "s", text, flush=True)


if __name__ == "__main__":
    everybody = [voice for voice in CAST if not voice.startswith("_")]
    if sys.argv[1] == "design":
        design(sys.argv[2:] or everybody)
    else:
        lines(sys.argv[2], sys.argv[3:] or everybody)
