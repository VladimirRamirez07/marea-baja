using System;
using System.Collections.Generic;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    /// <summary>What happens in every cinematic: cameras, movements and lines.</summary>
    public sealed class CinemaScripts
    {
        const float Curb = 0.15f;
        const float Terrace = 3.5f;
        const float BusLane = -29.15f;
        const float BusStop = -15f;

        static readonly Vector3 BusDoor = new Vector3(-12f, Curb, -31.05f);
        static readonly Vector3 PierEntrance = new Vector3(0f, 0f, 49.5f);
        static readonly Vector3 PierEnd = new Vector3(0f, 0f, 75f);

        readonly CinemaActor teo, tenaza, guardA, guardB, patrona, chispa, obando, rojas;
        readonly Transform bus;

        public CinemaScripts(Func<string, CinemaActor> find, Transform busBody)
        {
            teo = find("Teo");
            tenaza = find("Tenaza");
            guardA = find("Guard A");
            guardB = find("Guard B");
            patrona = find("La Patrona");
            chispa = find("Chispa");
            obando = find("Sargento Obando");
            rojas = find("Cadete Rojas");
            bus = busBody;
        }

        /// <summary>Hour of the sky in the scene, or null for the one of the game.</summary>
        public static float? HourOf(CinemaScene scene)
        {
            switch (scene)
            {
                case CinemaScene.Arrival: return 7.15f;
                case CinemaScene.Ledgers: return 22f;
                case CinemaScene.PoliceEnding: return 7.15f;
                case CinemaScene.PartnersEnding: return 20.5f;
                default: return null;
            }
        }

        public static Sound MusicOf(CinemaScene scene) => scene == CinemaScene.Arrival || scene == CinemaScene.PoliceEnding ? Sound.MusicDay : Sound.MusicNight;

        public CinemaShot[] Write(CinemaScene scene)
        {
            switch (scene)
            {
                case CinemaScene.Arrival: return Arrival();
                case CinemaScene.Warning: return Warning();
                case CinemaScene.Ledgers: return Ledgers();
                case CinemaScene.PoliceEnding: return PoliceEnding();
                default: return PartnersEnding();
            }
        }

        // Lines

        static CinemaLine Thought(string text) => new CinemaLine("Teo", "Teo", text);
        CinemaLine Teo(string text) => new CinemaLine("Teo", "Teo", text, teo);
        CinemaLine Tenaza(string text) => new CinemaLine("Tenaza", "Tenaza", text, tenaza);
        CinemaLine Patrona(string text) => new CinemaLine("La Patrona", Words.Of("La Patrona"), text, patrona);
        CinemaLine Chispa(string text) => new CinemaLine("Chispa", "Chispa", text, chispa);
        CinemaLine Obando(string text) => new CinemaLine("Sargento Obando", Words.Of("Sargento Obando"), text, obando);

        // The bus

        void PutBus(float x, float yaw = 90f, float z = BusLane)
        {
            bus.gameObject.SetActive(true);
            bus.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
        }

        void HideBus() => bus.gameObject.SetActive(false);

        static float Brake(float time, float seconds) => 1f - Mathf.Pow(1f - Mathf.Clamp01(time / seconds), 2f);

        static float Accelerate(float time) => 2.5f + 1.3f * time * time;

        /// <summary>Crosses the river, seen from the side of the sea or from the other one.</summary>
        CinemaShot OnTheBridge(bool leaves, params CinemaLine[] lines) => new CinemaShot
        {
            From = new Vector3(70f, 3.4f, -52f), To = new Vector3(74f, 3.0f, -50f),
            LookFrom = new Vector3(84f, 1.8f, -27f), LookTo = new Vector3(80f, 1.8f, -27f),
            FieldOfView = 40f, ShortestSeconds = 5f, Lines = lines,
            Begin = () => TownAudio.Play(Sound.Bus, 0.35f),
            During = time => PutBus(leaves ? 66f + time * 7f : 101f - time * 6f, leaves ? 90f : -90f, leaves ? -28.8f : -25.2f)
        };

        CinemaShot AtTheDoor(CinemaActor who, Action walk, params CinemaLine[] lines) => new CinemaShot
        {
            From = new Vector3(-7.4f, 1.55f, -33.9f), To = new Vector3(-7.9f, 1.55f, -33.7f),
            LookFrom = new Vector3(-11.9f, 1.4f, -31.2f), LookTo = new Vector3(-11.5f, 1.4f, -31.6f),
            FieldOfView = 44f, Lines = lines, Stage = BusDoor, StageRadius = 7f,
            Begin = () =>
            {
                PutBus(BusStop);
                walk();
            }
        };

        // Scenes

        CinemaShot[] Arrival() => new[]
        {
            new CinemaShot
            {
                From = new Vector3(24f, 7f, 104f), To = new Vector3(15f, 5.5f, 91f),
                LookFrom = new Vector3(0f, 3f, 45f), LookTo = new Vector3(-2f, 3f, 40f),
                FieldOfView = 46f, ShortestSeconds = 7.5f, FadesIn = true,
                Title = "Puerto Calma", Subtitle = Words.Of("En la costa, siete de la mañana"),
                Begin = HideBus,
                Lines = new[] { Thought(Words.Of("Mi tío decía que en Puerto Calma el mar te lo da todo.")) }
            },
            OnTheBridge(false, Thought(Words.Of("Nunca dijo que después pasa a cobrarlo."))),
            new CinemaShot
            {
                From = new Vector3(-2.6f, 0.75f, -25.4f), To = new Vector3(-3.6f, 0.9f, -25.2f),
                LookFrom = new Vector3(-17f, 1.5f, -28.8f), LookTo = new Vector3(-13f, 1.5f, -29f),
                FieldOfView = 44f, ShortestSeconds = 5f, Stage = BusDoor, StageRadius = 8f,
                Lines = new[] { Thought(Words.Of("Me dejó un cuarto, una olla y una llave oxidada.")) },
                During = time => PutBus(Mathf.Lerp(-37f, BusStop, Brake(time, 4.2f)))
            },
            AtTheDoor(teo, () =>
            {
                teo.Place(BusDoor, 180f);
                teo.Walk(new Vector3(-10.4f, Curb, -32.2f), 1.1f, 20f);
            }, new CinemaLine("Chofer", Words.Of("Chofer"), Words.Of("Última parada, joven."))),
            new CinemaShot
            {
                From = new Vector3(-9.4f, 1.5f, -21.9f), To = new Vector3(-9.7f, 1.5f, -22.6f),
                LookFrom = new Vector3(-10.4f, 1.3f, -32f), LookTo = new Vector3(-10.4f, 1.3f, -32f),
                FieldOfView = 36f, ShortestSeconds = 6f, Stage = BusDoor, StageRadius = 7f,
                Lines = new[] { Thought(Words.Of("Hay lugares que huelen a sal. Este huele a problemas.")) },
                Begin = () =>
                {
                    teo.Place(new Vector3(-10.4f, Curb, -32.2f), 10f);
                    TownAudio.Play(Sound.Bus, 0.6f);
                },
                During = time => PutBus(BusStop + Accelerate(time))
            },
            new CinemaShot
            {
                From = new Vector3(-9.75f, 1.76f, -30.2f), To = new Vector3(-9.85f, 1.76f, -30.4f),
                LookFrom = new Vector3(-10.4f, 1.72f, -32.2f), LookTo = new Vector3(-10.4f, 1.72f, -32.2f),
                FieldOfView = 32f, IsClose = true, Stage = BusDoor, StageRadius = 7f,
                Lines = new[]
                {
                    new CinemaLine("Chispa", Words.Of("Chispa, por teléfono"), Words.Of("Teo, ¿ya llegaste? Búscame en el callejón. Es urgente.")),
                    Teo(Words.Of("Ni siquiera he desempacado."))
                },
                Begin = () =>
                {
                    HideBus();
                    teo.Place(new Vector3(-10.4f, Curb, -32.2f), 15f);
                    TownAudio.Play(Sound.Message, 0.7f);
                }
            },
            new CinemaShot
            {
                From = new Vector3(0.9f, 1.5f, -19.6f), To = new Vector3(0.3f, 7f, -23f),
                LookFrom = new Vector3(0.8f, 1.5f, -10f), LookTo = new Vector3(0f, 4.5f, 25f),
                FieldOfView = 48f, ShortestSeconds = 8f, FadesOut = true, ShowsLogo = true, Stage = new Vector3(0.8f, 0f, -12f), StageRadius = 5f,
                Begin = () =>
                {
                    teo.Place(new Vector3(0.8f, 0f, -16.5f), 0f);
                    teo.Walk(new Vector3(0.6f, 0f, 2f), 1.4f, 0f);
                }
            }
        };

        void MeetAtThePier()
        {
            teo.Place(new Vector3(0.5f, 0f, 47.2f), 10f);
            tenaza.Place(new Vector3(1f, 0f, 49.4f), 190f);
            guardA.Place(new Vector3(-0.9f, 0f, 50.7f), 170f);
            guardB.Place(new Vector3(2.1f, 0f, 50.9f), 190f);
            foreach (var one in new[] { tenaza, guardA, guardB }) one.Watch(teo);
            teo.Watch(tenaza);
        }

        CinemaShot FaceOf(Vector3 camera, Vector3 face, Vector3 stage, Action begin, params CinemaLine[] lines) => new CinemaShot
        {
            From = camera, To = Vector3.Lerp(camera, face, 0.08f), LookFrom = face, LookTo = face,
            FieldOfView = 33f, ShortestSeconds = 2.6f, IsClose = true, Stage = stage, StageRadius = 9f, Begin = begin, Lines = lines
        };

        CinemaShot[] Warning() => new[]
        {
            new CinemaShot
            {
                From = new Vector3(-1.1f, 1.8f, 44.2f), To = new Vector3(-0.8f, 1.75f, 44.8f),
                LookFrom = new Vector3(0.8f, 1.35f, 50f), LookTo = new Vector3(0.9f, 1.4f, 50f),
                FieldOfView = 44f, ShortestSeconds = 4.5f, FadesIn = true, Stage = PierEntrance, StageRadius = 11f,
                Lines = new[] { Tenaza(Words.Of("Un consejo gratis, sobrino.")) },
                Begin = () =>
                {
                    MeetAtThePier();
                    guardA.Place(new Vector3(-0.6f, 0f, 55f), 180f);
                    guardB.Place(new Vector3(0.3f, 0f, 56f), 180f);
                    guardA.Walk(new Vector3(-0.9f, 0f, 50.7f), 1.5f, 170f);
                    guardB.Walk(new Vector3(2.1f, 0f, 50.9f), 1.6f, 190f);
                }
            },
            FaceOf(new Vector3(0.25f, 1.7f, 47.4f), new Vector3(1f, 1.82f, 49.4f), PierEntrance, MeetAtThePier, Tenaza(Words.Of("Tu tío también creyó que el malecón era de todos."))),
            FaceOf(new Vector3(1.15f, 1.66f, 48.95f), new Vector3(0.5f, 1.58f, 47.2f), PierEntrance, MeetAtThePier, Teo(Words.Of("¿Y qué le pasó?"))),
            FaceOf(new Vector3(0.45f, 1.55f, 47.7f), new Vector3(1f, 1.84f, 49.4f), PierEntrance, MeetAtThePier, Tenaza(Words.Of("Que se le acabó el malecón."))),
            new CinemaShot
            {
                From = new Vector3(-1.5f, 1.5f, 61.2f), To = new Vector3(-1.4f, 1.55f, 60.6f),
                LookFrom = new Vector3(-0.3f, 1.35f, 53f), LookTo = new Vector3(-0.4f, 1.5f, 55f),
                FieldOfView = 34f, Stage = new Vector3(0f, 0f, 56f), StageRadius = 14f,
                Lines = new[] { Tenaza(Words.Of("Patrona, el muchacho pagó. Pero tiene la misma cara del tío.")) },
                Begin = () =>
                {
                    teo.Leave();
                    tenaza.Place(new Vector3(-0.6f, 0f, 50.5f), 0f);
                    tenaza.Walk(new Vector3(-0.7f, 0f, 58f), 1f, 0f);
                    guardA.Place(new Vector3(-1.5f, 0f, 49.2f), 0f);
                    guardA.Walk(new Vector3(-1.5f, 0f, 56.5f), 1f, 0f);
                    guardB.Place(new Vector3(0.5f, 0f, 48.8f), 0f);
                    guardB.Walk(new Vector3(0.1f, 0f, 56f), 1f, 0f);
                }
            },
            new CinemaShot
            {
                From = new Vector3(-51.6f, 5.5f, 30.6f), To = new Vector3(-50.9f, 5.4f, 30f),
                LookFrom = new Vector3(-44f, 4.5f, 26.5f), LookTo = new Vector3(-43f, 4.5f, 25.5f),
                FieldOfView = 46f, ShortestSeconds = 4.5f, Stage = new Vector3(-48.5f, Terrace, 28f), StageRadius = 7f,
                Lines = new[] { Patrona(Words.Of("Entonces que lo cuiden. De lejos.")) },
                Begin = () => patrona.Place(new Vector3(-48.1f, Terrace, 28.4f), 95f)
            },
            new CinemaShot
            {
                From = new Vector3(-46.3f, 5.15f, 27.5f), To = new Vector3(-46.4f, 5.15f, 27.6f),
                LookFrom = new Vector3(-48.1f, 5f, 28.4f), LookTo = new Vector3(-48.1f, 5f, 28.4f),
                FieldOfView = 32f, IsClose = true, FadesOut = true, Stage = new Vector3(-48.5f, Terrace, 28f), StageRadius = 7f,
                Lines = new[] { Patrona(Words.Of("Las deudas se heredan. Las sorpresas también.")) },
                Begin = () => patrona.Place(new Vector3(-48.1f, Terrace, 28.4f), 105f)
            }
        };

        CinemaShot[] Ledgers()
        {
            void Read() => teo.Place(new Vector3(0.3f, 0f, 74.2f), 180f);
            return new[]
            {
                new CinemaShot
                {
                    From = new Vector3(9.5f, 1.9f, 69.5f), To = new Vector3(8f, 2f, 71.5f),
                    LookFrom = new Vector3(0.3f, 1.1f, 74.2f), LookTo = new Vector3(0.3f, 1.2f, 74.2f),
                    FieldOfView = 36f, ShortestSeconds = 5f, FadesIn = true, Stage = PierEnd, StageRadius = 24f, Begin = Read,
                    Lines = new[] { Teo(Words.Of("Nombres, fechas, cantidades. Medio pueblo le debe a la Patrona.")) }
                },
                FaceOf(new Vector3(0.75f, 1.62f, 72.5f), new Vector3(0.3f, 1.58f, 74.2f), PierEnd, Read, Teo(Words.Of("Y aquí está mi tío. Pagado. Hace dos años."))),
                new CinemaShot
                {
                    From = new Vector3(0.9f, 1.8f, 77.2f), To = new Vector3(0.8f, 4.2f, 80f),
                    LookFrom = new Vector3(0.1f, 1.5f, 66f), LookTo = new Vector3(0f, 3f, 50f),
                    FieldOfView = 46f, ShortestSeconds = 6f, FadesOut = true, Stage = PierEnd, StageRadius = 24f, Begin = Read,
                    Lines = new[] { Teo(Words.Of("Me cobraron una deuda que no existía.")) }
                }
            };
        }

        CinemaShot[] PoliceEnding()
        {
            void Arrest()
            {
                obando.Place(new Vector3(-0.5f, 0f, 47.6f), 15f);
                rojas.Place(new Vector3(1.3f, 0f, 47.3f), -10f);
                tenaza.Place(new Vector3(0.3f, 0f, 49.6f), 190f);
                guardA.Place(new Vector3(-1.4f, 0f, 50.9f), 170f);
                guardB.Place(new Vector3(1.9f, 0f, 51.2f), 190f);
                obando.Watch(tenaza);
                rojas.Watch(tenaza);
                tenaza.Watch(obando);
            }
            void Friends()
            {
                teo.Place(new Vector3(-0.9f, 0f, 48.7f), 5f);
                chispa.Place(new Vector3(0.3f, 0f, 48.6f), -5f);
            }
            return new[]
            {
                new CinemaShot
                {
                    From = new Vector3(-3.6f, 1.5f, 44.6f), To = new Vector3(-3.1f, 1.5f, 45f),
                    LookFrom = new Vector3(0.2f, 1.25f, 49f), LookTo = new Vector3(0.2f, 1.3f, 49f),
                    FieldOfView = 42f, FadesIn = true, Stage = PierEntrance, StageRadius = 11f, Begin = Arrest,
                    Lines = new[] { Obando(Words.Of("Tenaza. Traigo tres cuadernos y todo el día para leértelos.")) }
                },
                FaceOf(new Vector3(0.02f, 1.7f, 47.6f), new Vector3(0.3f, 1.83f, 49.6f), PierEntrance, Arrest, Tenaza(Words.Of("Esto es cosa del sobrino."))),
                FaceOf(new Vector3(0.15f, 1.66f, 49.2f), new Vector3(-0.5f, 1.64f, 47.6f), PierEntrance, Arrest, Obando(Words.Of("Esto es cosa de la ley. Camine."))),
                AtTheDoor(patrona, () =>
                {
                    patrona.Place(new Vector3(-9.6f, Curb, -32.2f), -60f);
                    patrona.Walk(new Vector3(-11.9f, Curb, -31.2f), 0.55f, 0f);
                }, Patrona(Words.Of("Que se queden con su muelle. Siempre hay otro mar."))),
                OnTheBridge(true),
                new CinemaShot
                {
                    From = new Vector3(-0.3f, 1.75f, 44.6f), To = new Vector3(-0.3f, 1.7f, 45.4f),
                    LookFrom = new Vector3(-0.3f, 1.5f, 56f), LookTo = new Vector3(-0.3f, 1.5f, 56f),
                    FieldOfView = 40f, Stage = PierEntrance, StageRadius = 11f,
                    Lines = new[] { Chispa(Words.Of("¿Y ahora qué, jefe?")), Teo(Words.Of("Ahora abrimos temprano.")) },
                    Begin = () =>
                    {
                        HideBus();
                        foreach (var gone in new[] { obando, rojas, tenaza, guardA, guardB, patrona }) gone.Leave();
                        Friends();
                        teo.Watch(chispa);
                        chispa.Watch(teo);
                    }
                },
                Farewell(Words.Of("El muelle es de todos"), Friends)
            };
        }

        CinemaShot[] PartnersEnding()
        {
            void Deal()
            {
                teo.Place(new Vector3(0f, 0f, 74.3f), 5f);
                patrona.Place(new Vector3(0.2f, 0f, 76.2f), 185f);
                tenaza.Place(new Vector3(1.6f, 0f, 76.9f), 200f);
                guardA.Place(new Vector3(-1.6f, 0f, 76.6f), 160f);
                teo.Watch(patrona);
                foreach (var one in new[] { patrona, tenaza, guardA }) one.Watch(teo);
            }
            return new[]
            {
                new CinemaShot
                {
                    From = new Vector3(-2.2f, 1.9f, 69.6f), To = new Vector3(-2.05f, 1.85f, 70.7f),
                    LookFrom = new Vector3(0.2f, 1.3f, 76f), LookTo = new Vector3(0.2f, 1.4f, 76f),
                    FieldOfView = 42f, ShortestSeconds = 5f, FadesIn = true, Stage = PierEnd, StageRadius = 24f,
                    Lines = new[] { Patrona(Words.Of("Tu tío nunca quiso sentarse a hablar conmigo.")) },
                    Begin = () =>
                    {
                        Deal();
                        teo.Place(new Vector3(0f, 0f, 70.4f), 0f);
                        teo.Walk(new Vector3(0f, 0f, 74.3f), 1.2f, 5f);
                    }
                },
                FaceOf(new Vector3(-0.35f, 1.6f, 74.45f), new Vector3(0.2f, 1.6f, 76.2f), PierEnd, Deal, Patrona(Words.Of("Tú sí. Eso te hace más listo. O más caro."))),
                FaceOf(new Vector3(0.6f, 1.64f, 75.95f), new Vector3(0f, 1.58f, 74.3f), PierEnd, Deal, Teo(Words.Of("Él ya le había pagado."))),
                new CinemaShot
                {
                    From = new Vector3(6.4f, 1.6f, 76f), To = new Vector3(5.6f, 1.6f, 75.9f),
                    LookFrom = new Vector3(0.1f, 1.25f, 75.3f), LookTo = new Vector3(0.1f, 1.25f, 75.3f),
                    FieldOfView = 34f, Stage = PierEnd, StageRadius = 24f,
                    Lines = new[] { Patrona(Words.Of("Y tú también vas a pagar. Pero como socio.")) },
                    Begin = () =>
                    {
                        Deal();
                        teo.Animator.Take();
                        patrona.Animator.Take();
                    }
                },
                FaceOf(new Vector3(-2f, 1.6f, 48.7f), new Vector3(-2.6f, 1.55f, 47f), PierEntrance, () => chispa.Place(new Vector3(-2.6f, 0f, 47f), 15f), Chispa(Words.Of("Ojalá sepas lo que haces, Teo."))),
                Farewell(Words.Of("Hay socios que salen caros"), () => teo.Place(new Vector3(0f, 0f, 80.6f), 0f))
            };
        }

        /// <summary>The town from the sea, with the name of the game.</summary>
        static CinemaShot Farewell(string words, Action begin) => new CinemaShot
        {
            From = new Vector3(6f, 3.4f, 92f), To = new Vector3(20f, 11f, 110f),
            LookFrom = new Vector3(0f, 1.8f, 70f), LookTo = new Vector3(-2f, 4f, 42f),
            FieldOfView = 46f, ShortestSeconds = 9f, FadesOut = true, ShowsLogo = true, Subtitle = words,
            Stage = PierEnd, StageRadius = 24f, Begin = begin
        };

        /// <summary>Everybody goes home.</summary>
        public void Clean()
        {
            foreach (var actor in new List<CinemaActor> { teo, tenaza, guardA, guardB, patrona, chispa, obando, rojas }) actor.Leave();
            HideBus();
        }
    }
}
