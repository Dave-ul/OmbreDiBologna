using System.Collections.Generic;
using NUnit.Framework;

namespace OmbreDiBologna.Tests
{
    /// <summary>La riga "Oggi puoi vedere ..." del luogo principale di una missione.</summary>
    public class RegoleTaccuinoTest
    {
        static SchedaLuogo Scheda(string id, string oggiBreve, params string[] missioni) => new()
        {
            Id = id,
            Nome = id,
            Riferimenti = new List<string> { id },
            RaggioScoperta = 10f,
            Oggi = "Un luogo.",
            OggiBreve = oggiBreve,
            Inventato = "Niente.",
            PrincipaleDi = new List<string>(missioni),
        };

        [Test]
        public void RigaOggi_DaIlTestoDelLuogoPrincipale()
        {
            var schede = new[]
            {
                Scheda("piazza-maggiore", "Oggi puoi vedere la piazza.", "il-bando"),
                Scheda("due-torri", "Oggi puoi vedere le torri.", "il-lume-dell-asinelli"),
            };

            Assert.AreEqual("Oggi puoi vedere le torri.", RegoleTaccuino.RigaOggi("il-lume-dell-asinelli", schede));
        }

        [Test]
        public void RigaOggi_MissioneSenzaLuogo_Nulla()
        {
            var schede = new[] { Scheda("piazza-maggiore", "Oggi puoi vedere la piazza.", "il-bando") };

            Assert.IsNull(RegoleTaccuino.RigaOggi("missione-inventata", schede));
            Assert.IsNull(RegoleTaccuino.RigaOggi("", schede));
            Assert.IsNull(RegoleTaccuino.RigaOggi(null, schede));
        }
    }
}
