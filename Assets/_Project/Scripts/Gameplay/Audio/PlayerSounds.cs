using System.Linq;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>Listens to what the player does and gives it a sound: steps, money, phone, screens and warnings of the police.</summary>
    public sealed class PlayerSounds : MonoBehaviour
    {
        const float AirSecondsToLand = 0.3f;
        const float LongestStep = 1.5f;

        static readonly int Wetness = Shader.PropertyToID("_TownWet");

        [SerializeField] Interactor player;
        [SerializeField] LawSystem law;
        [SerializeField] TownAmbience ambience;
        [SerializeField] LayerMask ground = ~0;

        PlayerInputReader input;
        PlayerMotor motor;
        IPlayerModal modal;
        Vector3 lastPosition;
        float walked, airTime;
        int cash, slot;
        bool putAway, curfew, flashlight;
        OfficerState[] states;

        public void Configure(Interactor interactor, LawSystem system, TownAmbience air, LayerMask solid)
        {
            player = interactor;
            law = system;
            ambience = air;
            ground = solid;
        }

        void Start()
        {
            input = player.Input;
            motor = input.Motor;
            lastPosition = motor.transform.position;
            cash = player.Wallet.Wallet.Cash;
            slot = player.Inventory.Hotbar.SelectedIndex;
            putAway = player.Inventory.Hotbar.IsPutAway;
            curfew = law.Town.IsCurfew;
            flashlight = input.IsFlashlightOn;
            states = law.Officers.Select(officer => officer.State).ToArray();
            player.Wallet.Wallet.Changed += OnCash;
            player.Messages.Posted += OnMessage;
        }

        void OnDestroy()
        {
            if (input == null) return;
            player.Wallet.Wallet.Changed -= OnCash;
            player.Messages.Posted -= OnMessage;
        }

        void Update()
        {
            Steps();
            Screens();
            Hands();
            Police();
        }

        void Steps()
        {
            var position = motor.transform.position;
            var step = position - lastPosition;
            lastPosition = position;
            step.y = 0f;
            bool grounded = motor.IsGrounded;
            if (grounded && airTime > AirSecondsToLand) TownAudio.Play(Sound.Land, 0.5f);
            airTime = grounded ? 0f : airTime + Time.deltaTime;
            // A bus trip is not a step.
            if (!grounded || step.magnitude > LongestStep) return;

            walked += step.magnitude;
            float speed = motor.PlanarSpeed;
            if (walked < 0.85f + speed * 0.2f) return;
            walked = 0f;
            float volume = motor.IsCrouching ? 0.12f : motor.IsSprinting ? 0.42f : 0.27f;
            TownAudio.Play(Footing.At(position, ground, Shader.GetGlobalFloat(Wetness) > 0.4f && ambience.Indoors < 0.5f), volume, Random.Range(0.92f, 1.08f));
        }

        void Screens()
        {
            var now = input.Modal;
            if (ReferenceEquals(now, modal)) return;
            switch (modal)
            {
                case Phone _: TownAudio.Play(Sound.PhoneClose, 0.6f); break;
                case StorageBox _: TownAudio.Play(Sound.ChestClose, 0.6f); break;
                case HidingSpot _: TownAudio.Play(Sound.StepGrass, 0.5f); break;
            }
            switch (now)
            {
                case Phone _: TownAudio.Play(Sound.PhoneOpen, 0.6f); break;
                case StorageBox _: TownAudio.Play(Sound.ChestOpen, 0.6f); break;
                case HidingSpot _: TownAudio.Play(Sound.StepGrass, 0.7f); break;
                case ArrestDialogue _: TownAudio.Play(Sound.Cuffs); break;
            }
            modal = now;
        }

        void Hands()
        {
            var hotbar = player.Inventory.Hotbar;
            if (hotbar.SelectedIndex != slot || hotbar.IsPutAway != putAway)
            {
                slot = hotbar.SelectedIndex;
                putAway = hotbar.IsPutAway;
                TownAudio.Play(Sound.Select, 0.5f);
            }
            if (input.IsFlashlightOn == flashlight) return;
            flashlight = input.IsFlashlightOn;
            TownAudio.Play(Sound.Switch, 0.6f);
        }

        void Police()
        {
            if (law.Town.IsCurfew != curfew)
            {
                curfew = law.Town.IsCurfew;
                TownAudio.Play(Sound.Bell, curfew ? 0.6f : 0.35f);
            }
            for (int i = 0; i < states.Length; i++)
            {
                var officer = law.Officers[i];
                if (officer.State == states[i]) continue;
                bool wasCalm = states[i] != OfficerState.Chasing && states[i] != OfficerState.Searching;
                states[i] = officer.State;
                if (officer.State == OfficerState.Chasing && wasCalm) TownAudio.PlayAt(Sound.Whistle, officer.EyePosition, 1f, 60f);
                else if (officer.State == OfficerState.Approaching) TownAudio.Play(Sound.Noticed, 0.7f);
            }
        }

        void OnCash()
        {
            int now = player.Wallet.Wallet.Cash;
            if (now != cash) TownAudio.Play(now > cash ? Sound.CashIn : Sound.CashOut, 0.6f);
            cash = now;
        }

        void OnMessage(string text)
        {
            if (text.StartsWith("Mensaje")) TownAudio.Play(Sound.Message, 0.6f);
        }
    }

    /// <summary>Which step fits the ground.</summary>
    public static class Footing
    {
        public static Sound At(Vector3 feet, LayerMask ground, bool wet)
        {
            string material = Physics.Raycast(feet + Vector3.up * 0.4f, Vector3.down, out var hit, 1.2f, ground, QueryTriggerInteraction.Ignore)
                && hit.collider.TryGetComponent<Renderer>(out var surface) && surface.sharedMaterial != null ? surface.sharedMaterial.name : string.Empty;
            if (Has(material, "Wood", "Door", "Plank", "Carpet")) return Sound.StepWood;
            if (Has(material, "Sand", "RiverBank")) return Sound.StepSand;
            if (Has(material, "Grass", "Hill")) return Sound.StepGrass;
            return wet ? Sound.StepWet : Sound.StepStone;
        }

        static bool Has(string material, params string[] words) => System.Array.Exists(words, word => material.Contains(word));
    }
}
