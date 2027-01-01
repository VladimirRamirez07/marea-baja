using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;

namespace MareaBaja.Gameplay
{
    public enum StoryStage
    {
        Arrival,
        Debt,
        Posters,
        Growth,
        Ledgers,
        Decision,
        Finished
    }

    /// <summary>The main story: the inherited debt and the fight for the pier against Los Cangrejos.</summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        public const int DebtAmount = 150;
        public const int InfluenceGoal = 30;
        public const int LedgerCount = 3;
        public const int GangOffer = 800;

        const int InterestPerDelay = 30;
        const int PosterInfluence = 10;
        const int SaleInfluence = 10;
        const float SeafrontStart = 34f;
        static readonly Vector3 PierEntrance = new Vector3(0f, 0.1f, 45f);

        [SerializeField] TownDirectory town;
        [SerializeField] Interactor player;
        [SerializeField] StoryCharacter collector;
        [SerializeField] CinemaDirector cinema;

        int dueDay = 3;
        int ledgers;

        public StoryStage Stage { get; private set; }
        public int Debt { get; private set; } = DebtAmount;
        public int Influence { get; private set; } = 100;
        public int LedgersFound => ledgers;
        public bool SidedWithPolice { get; private set; }
        public bool GuardsAreOut => Stage == StoryStage.Ledgers && (town.Clock.Hour >= 20f || town.Clock.Hour < 5f);

        public void Configure(TownDirectory directory, Interactor interactor, StoryCharacter tenaza)
        {
            town = directory;
            player = interactor;
            collector = tenaza;
        }

        public string Objective
        {
            get
            {
                switch (Stage)
                {
                    case StoryStage.Arrival: return Words.Of("Habla con Chispa en el callejón");
                    case StoryStage.Debt: return Words.Say($"Págale ${Debt} a Tenaza, en la entrada del muelle, antes de que acabe el día {dueDay}");
                    case StoryStage.Posters: return Words.Say($"Quítale el malecón a Los Cangrejos: arranca carteles y vende por allá (influencia {Influence}%, meta {InfluenceGoal}%)");
                    case StoryStage.Growth: return HasGrown ? Words.Of("Habla con Chispa") : Words.Of("Compra un negocio de fachada y contrata a alguien con Chispa");
                    case StoryStage.Ledgers: return Words.Say($"Roba los cuadernos del muelle de noche, sin que te vean ({ledgers}/{LedgerCount})");
                    case StoryStage.Decision: return Words.Of("Decide: entrega los cuadernos al Sargento Obando o véndeselos a Tenaza");
                    default: return string.Empty;
                }
            }
        }

        bool HasGrown => player.Enterprise.Fronts.Count > 0 && player.Enterprise.Employees.Any(e => e.IsHired);

        public SavedStory Capture() => new SavedStory { stage = (int)Stage, debt = Debt, dueDay = dueDay, influence = Influence, ledgers = ledgers, withPolice = SidedWithPolice };

        public void Restore(SavedStory saved)
        {
            Stage = (StoryStage)saved.stage;
            Debt = saved.debt;
            dueDay = saved.dueDay;
            Influence = saved.influence;
            ledgers = saved.ledgers;
            SidedWithPolice = saved.withPolice;
            if (SidedWithPolice) collector.Leave();
        }

        void Start()
        {
            if (Stage != StoryStage.Arrival) return;
            void CallTeo() => player.Messages.Post(Words.Of("Chispa: Teo, ya llegaste. Búscame en el callejón, es urgente"));
            if (GameSession.Mode == SessionMode.NewGame) cinema.Play(CinemaScene.Arrival, CallTeo);
            else CallTeo();
        }

        void Update()
        {
            if (Stage != StoryStage.Debt || town.Clock.Day <= dueDay) return;
            dueDay = town.Clock.Day + 1;
            Debt += InterestPerDelay;
            player.Messages.Post(Words.Say($"Tenaza: se te pasó el plazo. Ahora son ${Debt}"));
        }

        /// <summary>Answers that the story adds to a talk with a neighbor.</summary>
        public IEnumerable<DialogueOption> OptionsFor(Conversation talk)
        {
            if (talk.Neighbor.Profile.displayName != "Chispa") yield break;

            switch (Stage)
            {
                case StoryStage.Arrival:
                    yield return new DialogueOption(Words.Of("¿Qué era tan urgente?"), true, () =>
                    {
                        Stage = StoryStage.Debt;
                        talk.Say(Words.Say($"Lo que te dejó tu tío no es una herencia, es una deuda con Los Cangrejos: ${Debt}. Tenaza cobra en la entrada del muelle y tienes hasta el día {dueDay}. Por suerte también te dejó la olla."));
                    });
                    break;
                case StoryStage.Posters:
                    yield return new DialogueOption(Words.Of("¿Cómo saco a Los Cangrejos?"), true, () =>
                        talk.Say(Words.Of("Que la gente vea que no mandan. Arranca sus carteles rojos, hay cinco por el pueblo y te los marqué en el mapa. Y vende cerca del mar.")));
                    break;
                case StoryStage.Growth when HasGrown:
                    yield return new DialogueOption(Words.Of("Ya tenemos negocio. ¿Qué sigue?"), true, () =>
                    {
                        Stage = StoryStage.Ledgers;
                        talk.Say(Words.Of("Lo grande. En el muelle guardan tres cuadernos con todas sus cuentas. Ve de noche, agachado y detrás de los guardias. Si los consigues, son tuyos."));
                    });
                    break;
            }

            if (Stage >= StoryStage.Posters) yield return new DialogueOption(Words.Of("Necesito gente"), true, () => OfferEmployees(talk));
        }

        void OfferEmployees(Conversation talk)
        {
            var options = new List<DialogueOption>();
            foreach (var employee in player.Enterprise.Employees)
            {
                string label = employee.IsHired ? Words.Say($"{employee.name} ya trabaja contigo") : Words.Say($"{employee.name}, {Words.Of(employee.description)} (${employee.hiringCost} y ${employee.dailyWage} al día)");
                bool affordable = !employee.IsHired && player.Wallet.Wallet.Cash >= employee.hiringCost;
                options.Add(new DialogueOption(label, affordable, () =>
                {
                    player.Enterprise.Hire(employee);
                    player.Messages.Post(Words.Say($"{employee.name} ahora trabaja contigo"));
                    OfferEmployees(talk);
                }));
            }
            options.Add(new DialogueOption(Words.Of("Mejor otro tema"), true, talk.Restart));
            talk.Say(Words.Of("Conozco gente de confianza. Usan lo que dejes en tu baúl y cobran a las 7 de la mañana."), options);
        }

        public void TalkToCollector(SimpleDialogue talk)
        {
            switch (Stage)
            {
                case StoryStage.Arrival:
                    talk.Say(Words.Of("Este muelle tiene dueño. Circula, mirón."), talk.Close());
                    break;
                case StoryStage.Debt:
                    talk.Say(Words.Say($"Tú eres el sobrino. Tu tío nos debía ${Debt}. ¿Los traes?"),
                        new DialogueOption(Words.Say($"Pagar ${Debt}"), player.Wallet.Wallet.Cash >= Debt, () =>
                        {
                            player.Wallet.Wallet.TrySpend(Debt);
                            Stage = StoryStage.Posters;
                            cinema.Queue(CinemaScene.Warning);
                            talk.Say(Words.Of("Cuentas claras. Pero óyeme bien: el malecón es nuestro, y el que venda ahí, paga. La próxima vez no vengo solo."), talk.Close(Words.Of("Eso lo veremos")));
                        }),
                        talk.Close(Words.Of("Todavía no")));
                    break;
                case StoryStage.Decision:
                    talk.Say(Words.Say($"¿De dónde sacaste esos cuadernos? Mira, no hagamos un drama. La Patrona te da ${GangOffer} y te deja trabajar en paz."),
                        new DialogueOption(Words.Say($"Aceptar los ${GangOffer}"), true, () =>
                        {
                            Finish(withPolice: false);
                            talk.Say(Words.Of("Inteligente. Ahora somos socios, aunque a ninguno le guste."), talk.Close(Words.Of("Nos vemos, socio")));
                        }),
                        talk.Close(Words.Of("Lo voy a pensar")));
                    break;
                case StoryStage.Finished:
                    talk.Say(Words.Of("Socio. La Patrona manda saludos."), talk.Close());
                    break;
                default:
                    talk.Say(Words.Of("Te estoy viendo, sobrino."), talk.Close(Words.Of("Yo también a ti")));
                    break;
            }
        }

        public void TalkToOfficer(SimpleDialogue talk, Officer officer)
        {
            if (Stage == StoryStage.Decision && officer.IsSergeant)
            {
                talk.Say(Words.Of("¿Qué trae ahí, joven? Esos cuadernos no parecen de la escuela."),
                    new DialogueOption(Words.Of("Entregarle los cuadernos"), true, () =>
                    {
                        Finish(withPolice: true);
                        talk.Say(Words.Of("Quince años detrás de Los Cangrejos... Le debo una, Teo. Digamos que mi vista ya no es la de antes."), talk.Close(Words.Of("Cuídese, sargento")));
                    }),
                    talk.Close(Words.Of("Nada, sargento")));
                return;
            }
            talk.Say(SidedWithPolice && officer.IsSergeant ? Words.Of("Siga, Teo. Yo no vi nada.") : Words.Of("Circule, joven. No se quede ahí parado."), talk.Close(Words.Of("Buenas")));
        }

        void Finish(bool withPolice)
        {
            Stage = StoryStage.Finished;
            SidedWithPolice = withPolice;
            player.Enterprise.Open(Unlock.Trueno);
            if (withPolice)
            {
                Influence = 0;
                player.Enterprise.Open(Unlock.FishShop);
                collector.Leave();
                cinema.Queue(CinemaScene.PoliceEnding, () => player.Messages.Post(Words.Of("El muelle es libre. Nuevo producto: Trueno")));
            }
            else
            {
                player.Wallet.Wallet.Receive(GangOffer);
                cinema.Queue(CinemaScene.PartnersEnding, () => player.Messages.Post(Words.Of("Tregua con Los Cangrejos. Nuevo producto: Trueno")));
            }
        }

        // Events

        public void RegisterSale(Vector3 position)
        {
            if (TownMap.At(position) == TownMap.PuertoCalma && position.z > SeafrontStart) LowerInfluence(SaleInfluence);
        }

        public void RegisterPoster()
        {
            LowerInfluence(PosterInfluence);
            player.Messages.Post(Words.Say($"Cartel arrancado. Influencia de Los Cangrejos: {Influence}%"));
        }

        void LowerInfluence(int amount)
        {
            if (Stage != StoryStage.Posters) return;
            Influence = Mathf.Max(0, Influence - amount);
            if (Influence > InfluenceGoal) return;
            Stage = StoryStage.Growth;
            player.Enterprise.Open(Unlock.Coral);
            player.Messages.Post(Words.Of("El malecón respira. Nuevo producto: Coral, pídele cristal a Doña Mirna"));
        }

        public void RegisterLedger()
        {
            ledgers++;
            if (ledgers < LedgerCount)
            {
                player.Messages.Post(Words.Say($"Cuaderno {ledgers} de {LedgerCount}"));
                return;
            }
            Stage = StoryStage.Decision;
            cinema.Queue(CinemaScene.Ledgers, () => player.Messages.Post(Words.Of("Tienes los tres cuadernos. Ahora, ¿a quién se los das?")));
        }

        public void CaughtOnPier()
        {
            int taken = Mathf.Min(40, player.Wallet.Wallet.Cash / 2);
            player.Wallet.Wallet.TrySpend(taken);
            player.Input.CloseModal();
            player.Input.Motor.Teleport(PierEntrance, 180f);
            player.Messages.Post(taken > 0 ? Words.Say($"Los guardias te sacaron del muelle y te quitaron ${taken}") : Words.Of("Los guardias te sacaron del muelle"));
        }
    }
}
