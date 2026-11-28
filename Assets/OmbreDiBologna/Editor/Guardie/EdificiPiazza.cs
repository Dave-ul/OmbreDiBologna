using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Case della piazza di prova, ognuna aperta al centro da un vicolo: a sud e a ovest porticate (portico di 3 m che gira l'angolo,
    /// pilastri sulla facciata, piano di sopra sul portico), a nord e a est senza portico. A est, a nord del vicolo, un androne porta
    /// nel pozzo di luce, con i pioli per salire sul tetto; la parte del pozzo che dall'androne non si vede è un nascondiglio. Poi la
    /// loggia a nord-ovest, il pozzo al centro, casse e carro.
    /// </summary>
    public static class EdificiPiazza
    {
        /// <summary>Metà del lato della piazza, fino alla faccia delle case.</summary>
        public const float MezzaPiazza = 25f;
        const float ProfonditaCase = 4f;
        const float AltezzaCase = 9f;
        const float MezzoVicolo = 2f;

        const float ProfonditaPortico = 3f;
        const float MuroDietroIlPortico = 2f;
        const float AltezzaPortico = 3.6f;
        const float LatoPilastroPortico = 0.6f;
        const float PassoMassimoPilastri = 3.8f;

        /// <summary>Il pozzo di luce: interno del pozzo tra la facciata e il muro di fondo, in z tra i due blocchi di case.</summary>
        static readonly Vector2 PozzoZ = new(9f, 12f);
        const float SpessoreFacciataPozzo = 1f;
        const float SpessoreFondoPozzo = 0.4f;
        const float LarghezzaAndrone = 1.2f;
        const float AltezzaAndrone = 2.4f;
        /// <summary>Il nascondiglio comincia poco oltre il bordo dell'androne e arriva fin qui sotto il tetto.</summary>
        const float OltreLAndrone = 0.2f;
        const float SottoIlTetto = 2f;

        static readonly float[] PilastriLoggia = { -21f, -17.5f, -14f, -10.5f, -7f };
        const float ZPilastri = 20.5f;
        const float LatoPilastro = 0.8f;
        const float AltezzaLoggia = 4.5f;
        const float SpessoreTettoLoggia = 0.5f;

        static readonly Vector3 DimensioniPozzo = new(2.4f, 1.1f, 2.4f);
        static readonly Vector3[] Casse = { new(-18f, 0f, -10f), new(-19.3f, 0f, -10f), new(-18.6f, 0f, -8.7f), new(-18.6f, 1.2f, -10f) };
        const float LatoCassa = 1.2f;
        static readonly Vector3 CentroCarro = new(-10f, 0f, 10f);
        static readonly Vector3 DimensioniCarro = new(2f, 1.4f, 4f);

        static float EsternoPortici => MezzaPiazza + ProfonditaPortico + MuroDietroIlPortico;
        static float FondoPortico => MezzaPiazza + ProfonditaPortico;
        static float EsternoCase => MezzaPiazza + ProfonditaCase;

        /// <summary>Nel pozzo di luce, nella parte che dall'androne non si vede.</summary>
        public static Vector3 DentroIlPozzo => new(MezzaPiazza + (SpessoreFacciataPozzo + ProfonditaCase - SpessoreFondoPozzo) * 0.5f, 0f,
            (PozzoZ.x + LarghezzaAndrone + PozzoZ.y) * 0.5f);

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

        public static void Crea(Transform radice, in Materiali materiali)
        {
            var case_ = Gruppo("Case", radice);
            CreaCaseSenzaPortico(case_, materiali.Medio);
            CreaPorticati(case_, materiali);
            CreaPozzoDiLuce(case_, materiali);
            CreaLoggia(radice, materiali.Chiaro);
            CreaOstacoli(radice, materiali.Scuro, materiali.Legno);
        }

        /// <summary>A nord due file tra il vicolo e gli angoli; a est il blocco a sud del vicolo e quelli attorno al pozzo di luce.</summary>
        static void CreaCaseSenzaPortico(Transform genitore, Material muro)
        {
            foreach (var verso in new[] { -1f, 1f })
                Scatola($"Case nord {(verso > 0 ? "est" : "ovest")}", genitore, new Vector3(verso * MezzoVicolo, 0f, MezzaPiazza),
                    new Vector3(verso * MezzaPiazza, AltezzaCase, EsternoCase), muro);
            Scatola("Case est sud", genitore, new Vector3(MezzaPiazza, 0f, -EsternoCase), new Vector3(EsternoCase, AltezzaCase, -MezzoVicolo), muro);
            Scatola("Case est nord", genitore, new Vector3(MezzaPiazza, 0f, MezzoVicolo), new Vector3(EsternoCase, AltezzaCase, PozzoZ.x), muro);
            Scatola("Case est nord, oltre il pozzo", genitore, new Vector3(MezzaPiazza, 0f, PozzoZ.y),
                new Vector3(EsternoCase, AltezzaCase, EsternoCase), muro);
        }

        /// <summary>
        /// Le file porticate a sud (x da un angolo al vicolo) e a ovest (z); l'angolo sud-ovest è un pezzo di portico che le unisce,
        /// all'angolo nord-ovest il portico finisce contro le case nord.
        /// </summary>
        static void CreaPorticati(Transform genitore, in Materiali materiali)
        {
            var portici = Gruppo("Portici", genitore);
            var mezzoPilastro = LatoPilastroPortico * 0.5f;
            var dopoLAngolo = -MezzaPiazza + PassoMassimoPilastri;
            var primoDopoIlVicolo = MezzoVicolo + mezzoPilastro;
            var ultimoPrimaDelVicolo = -MezzoVicolo - mezzoPilastro;
            var ultimoInFondo = MezzaPiazza - mezzoPilastro;
            CreaFilaPorticata("Portico sud ovest", portici, -MezzaPiazza, -MezzoVicolo, true, dopoLAngolo, ultimoPrimaDelVicolo, materiali);
            CreaFilaPorticata("Portico sud est", portici, MezzoVicolo, MezzaPiazza, true, primoDopoIlVicolo, ultimoInFondo, materiali);
            CreaFilaPorticata("Portico ovest sud", portici, -EsternoPortici, -MezzoVicolo, false, -MezzaPiazza, ultimoPrimaDelVicolo, materiali);
            CreaFilaPorticata("Portico ovest nord", portici, MezzoVicolo, EsternoCase, false, primoDopoIlVicolo, ultimoInFondo, materiali);
            // L'angolo sud-ovest del portico è chiuso verso fuori dal muro di fondo della fila sud.
            Scatola("Angolo del portico", portici, new Vector3(-FondoPortico, 0f, -EsternoPortici), new Vector3(-MezzaPiazza, AltezzaPortico,
                -FondoPortico), materiali.Medio);
            // Il portico ovest finisce contro le case nord: all'angolo il piano terra è pieno.
            Scatola("Testata del portico ovest", portici, new Vector3(-FondoPortico, 0f, MezzaPiazza),
                new Vector3(-MezzaPiazza, AltezzaPortico, EsternoCase), materiali.Medio);
        }

        /// <summary>
        /// Una fila porticata tra <paramref name="da"/> e <paramref name="a"/> lungo il lato (x per il lato sud, z per quello ovest):
        /// muro di fondo, piano di sopra sul portico e pilastri sulla facciata, a passo uguale dal primo all'ultimo.
        /// </summary>
        static void CreaFilaPorticata(string nome, Transform genitore, float da, float a, bool sud, float primo, float ultimo, in Materiali materiali)
        {
            var fila = Gruppo(nome, genitore);
            Scatola("Muro di fondo", fila, Punto(sud, da, -EsternoPortici, 0f), Punto(sud, a, -FondoPortico, AltezzaPortico), materiali.Medio);
            Scatola("Piano sopra il portico", fila, Punto(sud, da, -EsternoPortici, AltezzaPortico), Punto(sud, a, -MezzaPiazza, AltezzaCase),
                materiali.Medio);
            var tratti = Mathf.Max(1, Mathf.CeilToInt((ultimo - primo) / PassoMassimoPilastri));
            for (var i = 0; i <= tratti; i++)
            {
                var lungo = Mathf.Lerp(primo, ultimo, (float)i / tratti);
                var centro = Punto(sud, lungo, -MezzaPiazza, 0f);
                Appoggiato($"Pilastro {i}", fila, centro, new Vector3(LatoPilastroPortico, AltezzaPortico, LatoPilastroPortico), materiali.Chiaro);
            }
        }

        /// <summary>Un punto del lato porticato: <paramref name="lungo"/> lungo il lato, <paramref name="dalCentro"/> verso fuori (negativo).</summary>
        static Vector3 Punto(bool sud, float lungo, float dalCentro, float quota) =>
            sud ? new Vector3(lungo, quota, dalCentro) : new Vector3(dalCentro, quota, lungo);

        /// <summary>
        /// Il pozzo di luce tra i due blocchi della fila est a nord del vicolo: facciata spessa con l'androne in fondo a sud, muro di
        /// fondo, pioli sulla parete nord per salire sul tetto. Il nascondiglio è la parte a nord dell'androne, fino a 2 m dal tetto.
        /// </summary>
        static void CreaPozzoDiLuce(Transform genitore, in Materiali materiali)
        {
            var pozzo = Gruppo("Pozzo di luce", genitore);
            var facciata = MezzaPiazza + SpessoreFacciataPozzo;
            var fondo = EsternoCase - SpessoreFondoPozzo;
            var finePorta = PozzoZ.x + LarghezzaAndrone;
            Scatola("Sopra l'androne", pozzo, new Vector3(MezzaPiazza, AltezzaAndrone, PozzoZ.x), new Vector3(facciata, AltezzaCase, finePorta),
                materiali.Medio);
            Scatola("Facciata sul pozzo", pozzo, new Vector3(MezzaPiazza, 0f, finePorta), new Vector3(facciata, AltezzaCase, PozzoZ.y),
                materiali.Medio);
            Scatola("Fondo del pozzo", pozzo, new Vector3(fondo, 0f, PozzoZ.x), new Vector3(EsternoCase, AltezzaCase, PozzoZ.y), materiali.Medio);
            var centroX = (facciata + fondo) * 0.5f;
            Pioli(pozzo, new Vector3(centroX, 0f, PozzoZ.y), Vector3.back, AltezzaCase, materiali.Legno);
            var nascondiglio = Gruppo("Nascondiglio del pozzo", pozzo);
            var inizio = finePorta + OltreLAndrone;
            var altezza = AltezzaCase - SottoIlTetto;
            nascondiglio.position = new Vector3(centroX, altezza * 0.5f, (inizio + PozzoZ.y) * 0.5f);
            nascondiglio.localScale = new Vector3(fondo - facciata, altezza, PozzoZ.y - inizio);
            nascondiglio.gameObject.AddComponent<Nascondiglio>().Imposta(TipoNascondiglio.PozzoDiLuce);
        }

        static void CreaLoggia(Transform radice, Material materiale)
        {
            var loggia = Gruppo("Loggia", radice);
            foreach (var x in PilastriLoggia)
                Appoggiato($"Pilastro {x}", loggia, new Vector3(x, 0f, ZPilastri), new Vector3(LatoPilastro, AltezzaLoggia, LatoPilastro), materiale);
            var primo = PilastriLoggia[0] - LatoPilastro;
            var ultimo = PilastriLoggia[^1] + LatoPilastro;
            var profondita = MezzaPiazza - ZPilastri + LatoPilastro * 0.5f;
            Blocco("Tetto della loggia", loggia, new Vector3((primo + ultimo) * 0.5f, AltezzaLoggia + SpessoreTettoLoggia * 0.5f,
                MezzaPiazza - profondita * 0.5f), new Vector3(ultimo - primo, SpessoreTettoLoggia, profondita), materiale);
        }

        static void CreaOstacoli(Transform radice, Material pietra, Material legno)
        {
            var ostacoli = Gruppo("Ostacoli", radice);
            Appoggiato("Pozzo", ostacoli, Vector3.zero, DimensioniPozzo, pietra);
            for (var i = 0; i < Casse.Length; i++)
                Appoggiato($"Cassa {i + 1}", ostacoli, Casse[i], Vector3.one * LatoCassa, legno);
            Appoggiato("Carro", ostacoli, CentroCarro, DimensioniCarro, legno);
        }

        /// <summary>Blocco tra due spigoli opposti, in qualsiasi ordine.</summary>
        static void Scatola(string nome, Transform genitore, Vector3 a, Vector3 b, Material materiale)
        {
            var minimo = Vector3.Min(a, b);
            var massimo = Vector3.Max(a, b);
            Blocco(nome, genitore, (minimo + massimo) * 0.5f, massimo - minimo, materiale);
        }
    }
}
