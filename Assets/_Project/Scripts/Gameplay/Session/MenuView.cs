using MareaBaja.Core;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace MareaBaja.Gameplay
{
    /// <summary>Draws the main menu, the pause and the options.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class MenuView : MonoBehaviour
    {
        const float SavedSeconds = 1.8f;
        static readonly string[] Levels = { "Baja", "Media", "Alta" };

        [SerializeField] PlayerInputReader input;
        [SerializeField] SaveSystem saves;
        [SerializeField] MenuStage stage;

        VisualElement root, hud, menu, logo, curtain, list, rows, savedNotice;
        Label title, note, loading;
        bool wasPaused, isLeaving;
        float openedAt;

        bool IsMainMenu => GameSession.Mode == SessionMode.Menu;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            hud = root.Q("hud");
            menu = root.Q("menu");
            logo = root.Q("menu-logo");
            title = root.Q<Label>("menu-title");
            note = root.Q<Label>("menu-note");
            list = root.Q("menu-list");
            rows = root.Q("menu-rows");
            curtain = root.Q("curtain");
            loading = root.Q<Label>("loading");
            savedNotice = root.Q("saved");
        }

        void Start()
        {
            openedAt = Time.unscaledTime;
            hud.style.display = IsMainMenu ? DisplayStyle.None : DisplayStyle.Flex;
            menu.EnableInClassList("hidden", !IsMainMenu);
            menu.EnableInClassList("menu--pause", !IsMainMenu);
            if (IsMainMenu) ShowMain();
        }

        void Update()
        {
            if (isLeaving) return;
            // The game appears little by little.
            float opening = 1f - Mathf.Clamp01((Time.unscaledTime - openedAt - 0.2f) / 1.1f);
            curtain.style.opacity = IsMainMenu ? Mathf.Max(opening, stage.Darkness) : opening;
            savedNotice.EnableInClassList("hidden", Time.unscaledTime > saves.SavedAt + SavedSeconds);
            if (IsMainMenu || input.IsPaused == wasPaused) return;
            wasPaused = input.IsPaused;
            menu.EnableInClassList("hidden", !wasPaused);
            if (wasPaused) ShowPause();
        }

        // Pages

        void ShowMain()
        {
            Clear(string.Empty);
            var saved = SaveFile.Read();
            if (saved != null)
            {
                int day = (int)(saved.minutes / Core.GameClock.MinutesPerDay) + 1;
                Add(Words.Of("Continuar"), () => Leave(SessionMode.Continue), Words.Say($"Día {day}, {Core.GameClock.Format(saved.minutes)}   {Words.Of(saved.district)}   ${saved.cash}"));
            }
            Add(Words.Of("Nueva partida"), () =>
            {
                if (saved == null) Leave(SessionMode.NewGame);
                else Ask(Words.Of("¿Empezar de nuevo?"), Words.Of("La partida guardada se va a reemplazar."), Words.Of("Sí, empezar de nuevo"), () => Leave(SessionMode.NewGame), ShowMain);
            });
            Add(Words.Of("Opciones"), () => ShowOptions(ShowMain));
            Add(Words.Of("Controles"), () => ShowControls(ShowMain));
            Add(GameSettings.Language == Language.Spanish ? "English" : "Español", () =>
            {
                SwitchLanguage();
                ShowMain();
            });
            Add(Words.Of("Salir"), Quit);
        }

        void ShowPause()
        {
            Clear(Words.Of("Pausa"));
            Add(Words.Of("Seguir jugando"), input.Resume);
            Add(Words.Of("Opciones"), () => ShowOptions(ShowPause));
            Add(Words.Of("Controles"), () => ShowControls(ShowPause));
            Add(Words.Of("Guardar y volver al menú"), () =>
            {
                if (GameSession.IsSaved && !saves.Save())
                {
                    Ask(Words.Of("No se pudo guardar"), Words.Of("Revisa que haya espacio en el disco."), Words.Of("Salir sin guardar"), () => Leave(SessionMode.Menu), ShowPause);
                    return;
                }
                Leave(SessionMode.Menu);
            });
            note.text = Words.Of("El juego se guarda solo.");
        }

        void ShowOptions(System.Action back)
        {
            // The screen changes at the end of the frame, so the answer is remembered here.
            bool isFullScreen = GameSettings.FullScreen;
            Clear(Words.Of("Opciones"));
            Row("Idioma / Language", LanguageName, _ =>
            {
                SwitchLanguage();
                ShowOptions(back);
            });
            Row(Words.Of("Volumen general"), () => Percent(GameSettings.Volume), step => GameSettings.Volume = Step(GameSettings.Volume, step, 0.1f, 0f, 1f));
            Row(Words.Of("Música del menú"), () => Percent(GameSettings.MusicVolume), step => GameSettings.MusicVolume = Step(GameSettings.MusicVolume, step, 0.1f, 0f, 1f));
            Row(Words.Of(GameSettings.IsTouch ? "Velocidad de la cámara" : "Velocidad del mouse"), () => Percent(GameSettings.Sensitivity), step => GameSettings.Sensitivity = Step(GameSettings.Sensitivity, step, 0.1f, 0.3f, 2.5f));
            Row(Words.Of("Gráficos"), () => Words.Of(Levels[(int)GameSettings.Graphics]), step => GameSettings.Graphics = (GraphicsLevel)Mathf.Clamp((int)GameSettings.Graphics + step, 0, Levels.Length - 1));
            if (!Application.isEditor && !GameSettings.IsTouch) Row(Words.Of("Pantalla completa"), () => isFullScreen ? Words.Of("Sí") : Words.Of("No"), step => GameSettings.FullScreen = isFullScreen = step > 0);
            Add(Words.Of("Volver"), back);
            note.text = Words.Of("Si el juego va lento, baja los gráficos.");
        }

        void ShowControls(System.Action back)
        {
            Clear(Words.Of("Controles"));
            foreach (var (action, key) in GameSettings.IsTouch ? new[]
            {
                (Words.Of("Moverse"), Words.Of("Pulgar izquierdo")), (Words.Of("Correr"), Words.Of("Empuja más lejos")), (Words.Of("Mirar"), Words.Of("Arrastra a la derecha")), (Words.Of("Interactuar"), Words.Of("La mano")),
                (Words.Of("Inventario"), Words.Of("Toca un espacio")), (Words.Of("Pausa"), Words.Of("Arriba a la derecha"))
            } : new[]
            {
                (Words.Of("Moverse"), "W A S D"), (Words.Of("Correr"), "Shift"), (Words.Of("Saltar"), Words.Of("Espacio")), (Words.Of("Agacharse"), "Ctrl"), (Words.Of("Interactuar"), "E"), (Words.Of("Soltar objeto"), "G"),
                (Words.Of("Teléfono"), "Tab"), (Words.Of("Linterna"), "F"), (Words.Of("Inventario"), Words.Of("1 a 8")), (Words.Of("Pausa"), "Esc")
            })
            {
                var row = NewRow(action);
                row.Add(NewLabel(key, "option__value"));
            }
            Add(Words.Of("Volver"), back);
        }

        void Ask(string question, string detail, string yes, System.Action accept, System.Action back)
        {
            Clear(question);
            note.text = detail;
            Add(yes, accept);
            Add(Words.Of("No, volver"), back);
        }

        static string LanguageName() => GameSettings.Language == Language.Spanish ? "Español" : "English";

        static void SwitchLanguage() => GameSettings.Language = GameSettings.Language == Language.Spanish ? Language.English : Language.Spanish;

        // Pieces

        void Clear(string heading)
        {
            title.text = heading;
            title.EnableInClassList("hidden", heading.Length == 0);
            logo.EnableInClassList("hidden", heading.Length > 0);
            note.text = string.Empty;
            list.Clear();
            rows.Clear();
        }

        void Add(string text, System.Action action, string detail = null)
        {
            var button = new Button(() =>
            {
                if (!isLeaving) action();
            }) { focusable = false };
            button.AddToClassList("menu__button");
            button.Add(NewLabel(text, "menu__text"));
            if (detail != null) button.Add(NewLabel(detail, "menu__detail"));
            list.Add(button);
        }

        void Row(string text, System.Func<string> value, System.Action<int> change)
        {
            var row = NewRow(text);
            var shown = NewLabel(value(), "option__value");
            void Side(string sign, int step)
            {
                var button = new Button(() =>
                {
                    change(step);
                    shown.text = value();
                }) { text = sign, focusable = false };
                button.AddToClassList("option__button");
                row.Add(button);
            }
            Side("-", -1);
            row.Add(shown);
            Side("+", 1);
        }

        VisualElement NewRow(string text)
        {
            var row = new VisualElement();
            row.AddToClassList("option");
            row.Add(NewLabel(text, "option__name"));
            rows.Add(row);
            return row;
        }

        static Label NewLabel(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

        static float Step(float value, int direction, float size, float min, float max) => Mathf.Clamp(Mathf.Round(value / size + direction) * size, min, max);

        // Leaving

        void Leave(SessionMode mode)
        {
            isLeaving = true;
            StartCoroutine(Load(mode));
        }

        IEnumerator Load(SessionMode mode)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                curtain.style.opacity = Mathf.Max(curtain.resolvedStyle.opacity, t);
                yield return null;
            }
            curtain.style.opacity = 1f;
            loading.RemoveFromClassList("hidden");
            yield return null;
            yield return null;
            GameSession.Begin(mode);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
