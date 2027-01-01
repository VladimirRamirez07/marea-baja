using System;

namespace MareaBaja.Core
{
    /// <summary>Short talks between neighbors in the street. The lines alternate between the two.</summary>
    public static class SmallTalk
    {
        static readonly string[][] Always =
        {
            new[] { "¿Y el bus?", "Viene. Siempre viene. Algún día.", "Esa fe mueve montañas, pero no buses." },
            new[] { "Te ves cansado.", "Es mi cara normal.", "Ah, entonces te ves bien." },
            new[] { "¿Supiste lo del pescado?", "¿Cuál pescado?", "Ese. Ya no hay." },
            new[] { "Me debes veinte.", "¿Yo? Si ayer eran diez.", "Son los intereses de la amistad." },
            new[] { "¿Qué vas a hacer hoy?", "Lo mismo de ayer.", "¿Y qué hiciste ayer?", "Nada. Me quedó a medias." },
            new[] { "Dicen que va a venir un turista.", "Ya hay uno.", "Otro, digo. Hay que prepararse." },
            new[] { "Mi primo abrió un negocio.", "¿De qué?", "De problemas, parece." },
            new[] { "Huele raro por aquí.", "Es el progreso.", "Huele a alga." },
            new[] { "Salude en la casa.", "Vivo solo.", "Salúdese, entonces." },
            new[] { "¿Viste al sobrino nuevo?", "Trabajador, el muchacho.", "Demasiado. Algo vende." },
            new[] { "Perdí las llaves otra vez.", "¿Y dónde las buscas?", "Aquí, que hay más luz." },
            new[] { "¿Cómo va la dieta?", "Excelente. Ya dejé de pesarme." }
        };

        static readonly string[][] Rain =
        {
            new[] { "Dijeron que hoy hacía sol.", "No dijeron dónde." },
            new[] { "Qué aguacero.", "Mientras no se inunde la pulpería, todo bien." },
            new[] { "¿Ese paraguas es mío?", "Era. Las cosas cambian.", "Como el clima." },
            new[] { "Con esta lluvia no sale nadie.", "Salimos nosotros.", "Por eso digo: nadie." }
        };

        static readonly string[][] Night =
        {
            new[] { "Ya casi es toque de queda.", "Diez minutitos más." },
            new[] { "¿Oíste ese ruido?", "Fue mi estómago.", "Pensé que era un perro." },
            new[] { "De noche este pueblo es otro.", "Sí, uno más oscuro." }
        };

        public static string[] Pick(Random random, bool isRaining, bool isNight)
        {
            var special = isRaining ? Rain : isNight ? Night : Always;
            var pool = random.NextDouble() < 0.6 ? special : Always;
            return pool[random.Next(pool.Length)];
        }
    }
}
