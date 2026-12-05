using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>Un edificio generato contro la sua riga di altezze-1506.tsv.</summary>
    public readonly struct ScartoAltezza
    {
        public readonly string Cosa;
        public readonly RigaAltezza Riga;
        public readonly float Generata;
        public readonly float Attesa;
        public readonly float Tolleranza;

        public ScartoAltezza(string cosa, RigaAltezza riga, float generata, float attesa, float tolleranza)
        {
            Cosa = cosa;
            Riga = riga;
            Generata = generata;
            Attesa = attesa;
            Tolleranza = tolleranza;
        }

        public float Scarto => System.Math.Abs(Generata - Attesa);
        public bool Dentro => Scarto <= Tolleranza + 1e-4f;

        public override string ToString() =>
            $"{Cosa}: {Generata:0.##} m contro {Attesa:0.##} m della riga \"{Riga.Nome}\" (riga {Riga.Riga}, ±{Tolleranza:0.##} m)" +
            (Dentro ? "" : " FUORI");
    }

    /// <summary>
    /// Confronta case, corpi d'angolo, chiostri e torri della città disposta con le righe e le loro tolleranze. La riga di una
    /// zona dice le case più alte: una casa con un piano in meno si confronta con la riga meno un piano alto.
    /// </summary>
    public static class ConfrontoAltezze
    {
        public static ScartoAltezza Confronta(string cosa, RigaAltezza riga, float generata, float attesa, ConfigAltezze config) =>
            new(cosa, riga, generata, attesa, config.Tolleranza(riga.Certezza, riga.Altezza1506));

        public static ScartoAltezza Casa(string cosa, ZonaAltezza zona, int piani, float altezza, TabellaAltezze tabella, AltezzeCase altezze,
            ConfigAltezze config)
        {
            var riga = tabella.Di(CategorieAltezze.Casa(zona));
            var attesa = riga.Altezza1506 - (altezze.PianiMassimi(zona) - piani) * altezze.PianoAlto;
            return Confronta(cosa, riga, altezza, attesa, config);
        }

        public static ScartoAltezza Chiostro(string cosa, int piani, float altezza, TabellaAltezze tabella, AltezzeCase altezze, ConfigAltezze config)
        {
            var riga = tabella.Di(CategorieAltezze.Chiostro);
            var attesa = riga.Altezza1506 - ((riga.Piani ?? piani) - piani) * altezze.PianoAlto;
            return Confronta(cosa, riga, altezza, attesa, config);
        }

        public static List<ScartoAltezza> Citta(CittaStorica citta, TabellaAltezze tabella, AltezzeCase altezze, ConfigAltezze config)
        {
            var scarti = new List<ScartoAltezza>();
            foreach (var isolato in citta.Isolati)
            {
                var convento = isolato.Tipo == TipoIsolato.Convento;
                foreach (var casa in isolato.Case)
                {
                    var cosa = $"isolato {isolato.Indice}, {casa}";
                    scarti.Add(convento && casa.Fronte >= DisposizioneBologna.PrimoFronteChiostro
                        ? Chiostro(cosa, casa.Piani, casa.AltezzaFacciata, tabella, altezze, config)
                        : Casa(cosa, casa.Zona, casa.Piani, casa.AltezzaFacciata, tabella, altezze, config));
                }
                for (var i = 0; i < isolato.Angoli.Count; i++)
                {
                    var angolo = isolato.Angoli[i];
                    var cosa = $"isolato {isolato.Indice}, corpo {i} ({angolo.Piani} piani)";
                    scarti.Add(convento
                        ? Chiostro(cosa, angolo.Piani, angolo.AltezzaFacciata, tabella, altezze, config)
                        : Casa(cosa, angolo.Zona, angolo.Piani, angolo.AltezzaFacciata, tabella, altezze, config));
                }
                foreach (var torre in isolato.Torri)
                {
                    var riga = tabella.Di(torre.Nome);
                    scarti.Add(Confronta(torre.Nome, riga, torre.Altezza, riga.Altezza1506, config));
                }
            }
            return scarti;
        }
    }
}
