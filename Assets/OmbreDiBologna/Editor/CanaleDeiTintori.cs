using UnityEngine;
using UnityEngine.Rendering;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Oltre il bordo nord della Palestra: un canale lungo X con sponde mezzo metro sopra l'acqua e un ponte basso;
    /// sulla sponda nord due vasche dei tintori (robbia e guado) e la casa dei tintori, dal cui tetto ci si tuffa
    /// nelle vasche; sulla sponda sud una torre di 12 m con i pioli, da cui ci si tuffa nel canale.
    /// </summary>
    public static class CanaleDeiTintori
    {
        public readonly struct Materiali
        {
            public readonly Material Chiaro, Medio, Scuro, Legno;

            public Materiali(Material chiaro, Material medio, Material scuro, Material legno)
            {
                Chiaro = chiaro;
                Medio = medio;
                Scuro = scuro;
                Legno = legno;
            }
        }

        const float OvestX = -40f;
        const float EstX = 40f;
        const float SpessoreTestata = 1f;
        const float BaseSponde = -6.5f;
        const float BaseVasche = -2.5f;

        const float SpondaSudZ = 40f;
        const float CanaleSudZ = 42f;
        const float CanaleNordZ = 48f;
        const float FondoCanale = -6f;
        const float SuperficieCanale = -0.5f;

        const float VascheSudZ = 51f;
        const float VascheNordZ = 54f;
        const float FineNordZ = 62f;
        const float FondoVasche = -2.2f;
        const float SuperficieVasche = -0.4f;
        /// <summary>Vasche: inizio e fine lungo X.</summary>
        static readonly Vector2 VascaRobbia = new(-8f, -5f);
        static readonly Vector2 VascaGuado = new(-3f, 0f);

        static readonly Vector2 PonteX = new(-21f, -18f);
        const float AppoggioPonte = 1f;
        const float PianoPonte = 0.3f;
        const float SpessorePonte = 0.15f;

        static readonly Vector3 PiedeTorre = new(12f, 0f, 36.5f);
        const float LatoTorre = 3f;
        const float AltezzaTorre = 12f;

        static readonly Vector2 CasaX = new(-9f, 1f);
        static readonly Vector2 CasaZ = new(56f, 60f);
        const float AltezzaCasa = 6f;

        /// <summary>I piedi sul punto di tuffo stanno così all'interno del bordo del tetto.</summary>
        const float RientroTuffo = 0.4f;
        const float PrimoPiolo = 2.4f;
        const float PassoPioli = 1.2f;
        const float LarghezzaPiolo = 1f;
        const float SporgenzaPiolo = 0.15f;
        const float SpessorePiolo = 0.12f;

        public static void Crea(Transform radice, in Materiali materiali)
        {
            var gruppo = Gruppo("Canale dei tintori", radice);
            CreaCanale(gruppo, materiali);
            CreaSpondaNord(gruppo, materiali);
            CreaPonte(gruppo, materiali.Legno);
            CreaTorre(gruppo, materiali);
            CreaCasa(gruppo, materiali);
        }

        static void CreaCanale(Transform genitore, in Materiali materiali)
        {
            var canale = Gruppo("Canale", genitore);
            Scatola("Sponda sud", canale, new Vector3(OvestX, BaseSponde, SpondaSudZ), new Vector3(EstX, 0f, CanaleSudZ), materiali.Medio);
            Scatola("Letto", canale, new Vector3(OvestX, BaseSponde, CanaleSudZ), new Vector3(EstX, FondoCanale, CanaleNordZ), materiali.Scuro);
            Scatola("Testata ovest", canale, new Vector3(OvestX - SpessoreTestata, BaseSponde, CanaleSudZ),
                new Vector3(OvestX, 0f, CanaleNordZ), materiali.Medio);
            Scatola("Testata est", canale, new Vector3(EstX, BaseSponde, CanaleSudZ),
                new Vector3(EstX + SpessoreTestata, 0f, CanaleNordZ), materiali.Medio);
            var colore = MaterialiPalestra.Trasparente("Canale_Acqua", MaterialiPalestra.AcquaCanale);
            Specchio("Acqua", canale, new Vector3(OvestX, FondoCanale, CanaleSudZ), new Vector3(EstX, SuperficieCanale, CanaleNordZ),
                colore, false);
        }

        /// <summary>Terreno della sponda nord con le due vasche scavate.</summary>
        static void CreaSpondaNord(Transform genitore, in Materiali materiali)
        {
            var sponda = Gruppo("Sponda nord", genitore);
            Scatola("Argine", sponda, new Vector3(OvestX, BaseSponde, CanaleNordZ), new Vector3(EstX, 0f, VascheSudZ), materiali.Medio);
            Scatola("Cortile", sponda, new Vector3(OvestX, BaseVasche, VascheNordZ), new Vector3(EstX, 0f, FineNordZ), materiali.Chiaro);
            StrisciaTraLeVasche("Tra le vasche, ovest", sponda, OvestX, VascaRobbia.x, materiali.Chiaro);
            StrisciaTraLeVasche("Tra le vasche, centro", sponda, VascaRobbia.y, VascaGuado.x, materiali.Chiaro);
            StrisciaTraLeVasche("Tra le vasche, est", sponda, VascaGuado.y, EstX, materiali.Chiaro);
            CreaVasca("Vasca della robbia", sponda, VascaRobbia, MaterialiPalestra.VascaRobbia, materiali.Scuro);
            CreaVasca("Vasca del guado", sponda, VascaGuado, MaterialiPalestra.VascaGuado, materiali.Scuro);
        }

        static void StrisciaTraLeVasche(string nome, Transform genitore, float daX, float aX, Material materiale) =>
            Scatola(nome, genitore, new Vector3(daX, BaseVasche, VascheSudZ), new Vector3(aX, 0f, VascheNordZ), materiale);

        static void CreaVasca(string nome, Transform genitore, Vector2 x, Color colore, Material fondo)
        {
            var vasca = Gruppo(nome, genitore);
            Scatola("Fondo", vasca, new Vector3(x.x, BaseVasche, VascheSudZ), new Vector3(x.y, FondoVasche, VascheNordZ), fondo);
            var tinta = MaterialiPalestra.Trasparente($"{nome.Replace(' ', '_')}", colore);
            Specchio("Tintura", vasca, new Vector3(x.x, FondoVasche, VascheSudZ), new Vector3(x.y, SuperficieVasche, VascheNordZ),
                tinta, true);
        }

        static void CreaPonte(Transform genitore, Material legno) =>
            Scatola("Ponte", genitore, new Vector3(PonteX.x, PianoPonte - SpessorePonte, CanaleSudZ - AppoggioPonte),
                new Vector3(PonteX.y, PianoPonte, CanaleNordZ + AppoggioPonte), legno);

        /// <summary>Torre sulla sponda sud: pioli sul lato sud, tuffo dal lato nord nel mezzo del canale.</summary>
        static void CreaTorre(Transform genitore, in Materiali materiali)
        {
            var torre = Gruppo("Torre dei tuffi", genitore);
            Appoggiato("Torre", torre, PiedeTorre, new Vector3(LatoTorre, AltezzaTorre, LatoTorre), materiali.Scuro);
            var sud = PiedeTorre.z - LatoTorre * 0.5f;
            CreaPioli(torre, new Vector3(PiedeTorre.x, 0f, sud), Vector3.back, AltezzaTorre, materiali.Legno);
            var nord = PiedeTorre.z + LatoTorre * 0.5f;
            var partenza = new Vector3(PiedeTorre.x, AltezzaTorre, nord - RientroTuffo);
            var bersaglio = new Vector3(PiedeTorre.x, SuperficieCanale, (CanaleSudZ + CanaleNordZ) * 0.5f);
            CreaPuntoTuffo("Tuffo nel canale", torre, partenza, Vector3.forward, bersaglio);
        }

        /// <summary>Casa dei tintori sul cortile: pioli sul lato est, un tuffo dal tetto in ciascuna vasca.</summary>
        static void CreaCasa(Transform genitore, in Materiali materiali)
        {
            var casa = Gruppo("Casa dei tintori", genitore);
            var piede = new Vector3((CasaX.x + CasaX.y) * 0.5f, 0f, (CasaZ.x + CasaZ.y) * 0.5f);
            Appoggiato("Casa", casa, piede, new Vector3(CasaX.y - CasaX.x, AltezzaCasa, CasaZ.y - CasaZ.x), materiali.Chiaro);
            CreaPioli(casa, new Vector3(CasaX.y, 0f, piede.z), Vector3.right, AltezzaCasa, materiali.Legno);
            TuffoInVasca("Tuffo nella robbia", casa, VascaRobbia);
            TuffoInVasca("Tuffo nel guado", casa, VascaGuado);
        }

        static void TuffoInVasca(string nome, Transform genitore, Vector2 vasca)
        {
            var x = (vasca.x + vasca.y) * 0.5f;
            var partenza = new Vector3(x, AltezzaCasa, CasaZ.x + RientroTuffo);
            var bersaglio = new Vector3(x, SuperficieVasche, (VascheSudZ + VascheNordZ) * 0.5f);
            CreaPuntoTuffo(nome, genitore, partenza, Vector3.back, bersaglio);
        }

        static void CreaPuntoTuffo(string nome, Transform genitore, Vector3 partenza, Vector3 avanti, Vector3 bersaglio)
        {
            var punto = Gruppo(nome, genitore);
            punto.SetPositionAndRotation(partenza, Quaternion.LookRotation(avanti));
            var arrivo = Gruppo("Bersaglio", punto);
            arrivo.position = bersaglio;
            punto.gameObject.AddComponent<PuntoTuffo>().Imposta(arrivo);
        }

        /// <summary>Pioli in colonna su una faccia (in <paramref name="faccia"/>, quota zero, normale <paramref name="fuori"/>), l'ultimo in cima con sommità.</summary>
        static void CreaPioli(Transform genitore, Vector3 faccia, Vector3 fuori, float cima, Material legno)
        {
            var pioli = Gruppo("Pioli", genitore);
            var i = 0;
            for (var quota = PrimoPiolo; quota < cima - PassoPioli * 0.5f; quota += PassoPioli)
                CreaPiolo($"Piolo {i++}", pioli, faccia, fuori, quota, false, legno);
            CreaPiolo("Cornice in cima", pioli, faccia, fuori, cima, true, legno);
        }

        static void CreaPiolo(string nome, Transform genitore, Vector3 faccia, Vector3 fuori, float quota, bool sommita, Material legno)
        {
            var presa = Gruppo(nome, genitore);
            var bordo = faccia + Vector3.up * quota;
            presa.SetPositionAndRotation(bordo + fuori * SporgenzaPiolo, Quaternion.LookRotation(fuori));
            presa.gameObject.isStatic = true;
            presa.gameObject.AddComponent<Appiglio>().Imposta(LarghezzaPiolo, sommita);
            var centro = bordo + fuori * (SporgenzaPiolo * 0.5f) + Vector3.down * (SpessorePiolo * 0.5f);
            // Gli assi locali dell'appiglio: X lungo il bordo, Z fuori dal muro.
            Decoro("Bordo", presa, centro, new Vector3(LarghezzaPiolo, SpessorePiolo, SporgenzaPiolo), legno);
        }

        static void Scatola(string nome, Transform genitore, Vector3 minimo, Vector3 massimo, Material materiale) =>
            Blocco(nome, genitore, (minimo + massimo) * 0.5f, massimo - minimo, materiale);

        /// <summary>Volume d'acqua visibile e senza collider, con il componente Acqua.</summary>
        static void Specchio(string nome, Transform genitore, Vector3 minimo, Vector3 massimo, Material materiale, bool nasconde)
        {
            var acqua = Decoro(nome, genitore, (minimo + massimo) * 0.5f, massimo - minimo, materiale);
            acqua.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            acqua.gameObject.AddComponent<Acqua>().Imposta(nasconde);
        }
    }
}
