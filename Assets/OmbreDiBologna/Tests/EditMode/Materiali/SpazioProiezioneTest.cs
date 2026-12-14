using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class SpazioProiezioneTest
    {
        const float Tolleranza = 1e-3f;

        GameObject isolato;
        GameObject casa;
        GameObject muro;
        GameObject pezzo;

        [TearDown]
        public void Pulisci()
        {
            foreach (var oggetto in new[] { isolato, casa, muro, pezzo })
                if (oggetto != null) Object.DestroyImmediate(oggetto);
            isolato = casa = muro = pezzo = null;
        }

        /// <summary>Isolato all'origine, una casa ruotata di 45 gradi verso la sua strada, un muro dentro la casa.</summary>
        void CasaRuotata()
        {
            isolato = new GameObject("Isolato");
            casa = new GameObject("Casa");
            casa.transform.SetParent(isolato.transform, false);
            casa.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            casa.transform.localPosition = new Vector3(10f, 0f, -3f);
            muro = new GameObject("Muro");
            muro.transform.SetParent(casa.transform, false);
            muro.transform.localPosition = new Vector3(2f, 1f, 0f);
        }

        [Test]
        public void CasaRuotata_ProiettaNelloSpazioDellaCasa()
        {
            CasaRuotata();
            var matrice = SpazioProiezione.Matrice(isolato.transform, muro.transform);
            var asse = matrice.MultiplyVector(Vector3.right);
            // La casa è ruotata: lo spazio dell'isolato darebbe un asse a 45 gradi, quello della casa no.
            Assert.AreEqual(1f, asse.x, Tolleranza, "il lato lungo del muro resta orizzontale nello spazio del corpo");
            Assert.AreEqual(0f, asse.z, Tolleranza, "la casa ruotata non deve inclinare i corsi del muro");
        }

        [Test]
        public void CasaRuotata_MuriNonStirati()
        {
            CasaRuotata();
            var matrice = SpazioProiezione.Matrice(isolato.transform, muro.transform);
            var cubo = MeshDiProva.Cubo(Vector3.zero, new Vector3(2f, 3f, 1f));
            var vertici = new Vector3[cubo.Vertici.Length];
            for (var i = 0; i < vertici.Length; i++) vertici[i] = matrice.MultiplyPoint3x4(cubo.Vertici[i]);
            var uv = ProiezioneUv.Scatola(vertici, cubo.Normali, cubo.Triangoli, 1f);
            var (minimo, massimo) = Estremi(uv, 16);
            Assert.AreEqual(2f, massimo.x - minimo.x, 1e-3f, "i 2 m del muro restano 2 m");
            Assert.AreEqual(3f, massimo.y - minimo.y, 1e-3f, "i 3 m di altezza restano 3 m");
        }

        [Test]
        public void Corpo_EIlFiglioDirettoDellIsolato()
        {
            CasaRuotata();
            Assert.AreEqual(casa.transform, SpazioProiezione.Corpo(isolato.transform, muro.transform),
                "il corpo è la casa, non il muro");
            pezzo = new GameObject("Pezzo");
            pezzo.transform.SetParent(muro.transform, false);
            Assert.AreEqual(casa.transform, SpazioProiezione.Corpo(isolato.transform, pezzo.transform),
                "anche due livelli sotto vale la casa");
        }

        [Test]
        public void FiglioDiretto_SenzaLaSuaScala()
        {
            isolato = new GameObject("Isolato");
            isolato.transform.localPosition = new Vector3(5f, 0f, 5f);
            pezzo = new GameObject("Pezzo");
            pezzo.transform.SetParent(isolato.transform, false);
            pezzo.transform.localPosition = new Vector3(1f, 2f, 3f);
            pezzo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            pezzo.transform.localScale = new Vector3(2f, 1f, 1f);
            Assert.IsNull(SpazioProiezione.Corpo(isolato.transform, pezzo.transform), "il pezzo è figlio diretto");
            var matrice = SpazioProiezione.Matrice(isolato.transform, pezzo.transform);
            Assert.AreEqual(1f, matrice.MultiplyVector(pezzo.transform.right).magnitude, Tolleranza,
                "la scala del pezzo non entra nella proiezione");
            var origine = matrice.MultiplyPoint3x4(Vector3.zero);
            Assert.AreEqual(1f, origine.x, Tolleranza, "il pezzo resta dove sta, rispetto all'isolato");
            Assert.AreEqual(3f, origine.z, Tolleranza);
        }

        /// <summary>
        /// Una primitiva figlia diretta (il corpo di un mulino, un tratto d'acqua) ha nella scala la sua misura: la
        /// proiezione deve portarla, se no i mattoni diventano giganti e l'acqua una macchia sola.
        /// </summary>
        [Test]
        public void PrimitivaFigliaDiretta_PortaLaSuaScala()
        {
            isolato = new GameObject("Mulino");
            pezzo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pezzo.transform.SetParent(isolato.transform, false);
            pezzo.transform.localPosition = new Vector3(1f, 2f, 3f);
            pezzo.transform.localScale = new Vector3(8f, 6f, 4f);
            var matrice = SpazioProiezione.MatricePrimitiva(isolato.transform, pezzo.transform);
            Assert.AreEqual(8f, matrice.MultiplyVector(Vector3.right).magnitude, Tolleranza, "la larghezza è 8 m");
            Assert.AreEqual(6f, matrice.MultiplyVector(Vector3.up).magnitude, Tolleranza, "l'altezza è 6 m");
            var origine = matrice.MultiplyPoint3x4(Vector3.zero);
            Assert.AreEqual(1f, origine.x, Tolleranza);
            Assert.AreEqual(3f, origine.z, Tolleranza);
        }

        [Test]
        public void Matrice_ArgomentiMancanti()
        {
            Assert.Throws<System.ArgumentException>(() => SpazioProiezione.Matrice(null, null));
            var solo = new GameObject("Solo");
            try
            {
                Assert.Throws<System.ArgumentException>(() => SpazioProiezione.Matrice(solo.transform, null));
            }
            finally
            {
                Object.DestroyImmediate(solo);
            }
        }

        static (Vector2 minimo, Vector2 massimo) Estremi(Vector2[] uv, int primo)
        {
            var minimo = new Vector2(float.MaxValue, float.MaxValue);
            var massimo = new Vector2(float.MinValue, float.MinValue);
            for (var i = primo; i < primo + MeshDiProva.VerticiPerFaccia; i++)
            {
                minimo = Vector2.Min(minimo, uv[i]);
                massimo = Vector2.Max(massimo, uv[i]);
            }
            return (minimo, massimo);
        }
    }
}
