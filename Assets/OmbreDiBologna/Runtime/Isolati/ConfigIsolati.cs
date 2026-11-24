using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti degli isolati sulla pianta storica. Le distanze sono in metri di gioco (la pianta è in scala, le case no),
    /// tranne le misure delle torri, in metri reali. Le misure delle case restano in <see cref="ConfigCitta"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config isolati", fileName = "ConfigIsolati")]
    public sealed class ConfigIsolati : ScriptableObject
    {
        [Serializable]
        public struct StradaPorticata
        {
            [Tooltip("Nome della via come in OpenStreetMap.")]
            public string Nome;
            [Tooltip("Sigla della fonte in Docs/storia-1506.md.")]
            public string Fonte;
        }

        [Header("Contorni (m)")]
        [Tooltip("Un punto che si scosta meno di così dalla retta dei vicini si toglie.")]
        [Min(0f)] public float TolleranzaSemplifica = 0.4f;
        [Tooltip("I lati più corti si tolgono e si rimette l'angolo.")]
        [Min(0f)] public float LatoMinimo = 2.5f;
        [Tooltip("Distanza della facciata dal contorno di una piazza.")]
        [Min(0f)] public float MarginePiazza = 0.5f;
        [Tooltip("Distanza delle case dal confine sulle mura: la strada che corre dentro le mura.")]
        [Min(0f)] public float DistanzaDalleMura = 4f;
        [Tooltip("Mezza larghezza delle vie che non sono tra le strade della pianta.")]
        [Min(0f)] public float MezzaStradaPredefinita = 2f;
        [Tooltip("Angolo di svolta oltre cui uno spigolo è troppo acuto per l'anello delle case (gradi).")]
        [Range(90f, 175f)] public float SvoltaMassima = 135f;

        [Header("Profondità delle case (m)")]
        [Tooltip("Negli isolati stretti la profondità scende di questo fattore finché l'anello non sta dentro.")]
        [Range(0.5f, 0.95f)] public float RiduzioneProfondita = 0.85f;
        [Tooltip("Sotto questa profondità l'isolato diventa un unico blocco con la terrazza.")]
        [Min(4f)] public float ProfonditaMinima = 6f;
        [Tooltip("Isolati più grandi di così non diventano un blocco unico (m²).")]
        [Min(0f)] public float AreaMassimaMassa = 2500f;

        [Header("Dal centro alle mura")]
        [Tooltip("Lotti al centro, in metri: più stretti.")]
        public Vector2 LottiCentro = new(5f, 7f);
        [Tooltip("Lotti vicino alle mura, in metri: più larghi.")]
        public Vector2 LottiMura = new(7f, 10f);
        [Tooltip("Piani al centro, contando il piano terra.")]
        public Vector2Int PianiCentro = new(3, 4);
        [Tooltip("Piani vicino alle mura.")]
        public Vector2Int PianiMura = new(2, 3);

        [Header("Orti (veduta del 1575, TCI-Levante)")]
        [Tooltip("Da questa frazione del cammino tra il centro e le mura gli isolati possono essere orti.")]
        [Range(0f, 1f)] public float SogliaOrti = 0.6f;
        [Range(0f, 1f)] public float ProbabilitaOrto = 0.6f;
        [Tooltip("Parte dei lotti di un fronte che resta costruita in un orto, in una fila sola.")]
        [Range(0f, 1f)] public float QuotaCaseOrto = 0.35f;
        [Tooltip("Muro di cinta di orti e conventi, con la cima come appiglio.")]
        [Min(1f)] public float AltezzaMuro = 2.8f;
        [Min(0.2f)] public float SpessoreMuro = 0.6f;

        [Header("Conventi")]
        [Min(8f)] public float LatoChiostro = 22f;
        [Tooltip("Profondità delle ali del chiostro.")]
        [Min(4f)] public float ProfonditaChiostro = 7f;
        [Min(1)] public int PianiChiostro = 2;

        [Header("Torri (metri reali)")]
        [Tooltip("Lato della base quando il file delle torri non lo dice.")]
        [Min(3f)] public float LatoTorre = 7.5f;
        [Tooltip("Metri di gioco per metro reale in altezza: le case sono a grandezza vera.")]
        [Range(0.1f, 1f)] public float ScalaAltezzaTorri = 1f;
        [Min(0.5f)] public float PassoAppigliTorre = 2.4f;
        [Min(0.5f)] public float PrimoAppiglioTorre = 2.4f;
        [Min(0f)] public float MargineAppigliTorre = 0.6f;
        [Tooltip("Spazio libero attorno alla torre in cui non resta nessuna casa.")]
        [Min(0f)] public float SpazioAttornoTorre = 0.3f;

        [Header("Canali")]
        [Tooltip("Le case più vicine di così alla linea di un canale scoperto si tolgono: lì passa l'acqua.")]
        [Min(0f)] public float MargineCanale = 3f;

        [Header("Colori")]
        public Color Orto = new(0.36f, 0.45f, 0.24f);
        public Color Muro = new(0.66f, 0.38f, 0.26f);

        [Header("Portici")]
        [Tooltip("Lo statuto del 1288 impone il portico alle case nuove; qui le vie con portici documentati prima del 1506.")]
        public List<StradaPorticata> StradePorticate = new()
        {
            new() { Nome = "Strada Maggiore", Fonte = "SDB-1288" },
            new() { Nome = "Via Marsala", Fonte = "SDB-1288" },
            new() { Nome = "Piazza della Mercanzia", Fonte = "SDB-1288" },
            new() { Nome = "Via San Nicolò", Fonte = "SDB-1288" },
            new() { Nome = "Via del Carro", Fonte = "SDB-1288" },
            new() { Nome = "Via Santa Caterina", Fonte = "SDB-1288" },
            new() { Nome = "Via Saragozza", Fonte = "SDB-1288" },
            new() { Nome = "Via Zamboni", Fonte = "SDB-1288" },
            new() { Nome = "Piazza Santo Stefano", Fonte = "SDB-1288" },
            new() { Nome = "Via Altabella", Fonte = "SDB-1288" },
            new() { Nome = "Via Begatto", Fonte = "UNIBO-Portico" },
            new() { Nome = "Piazza Maggiore", Fonte = "SB-Podesta" },
        };

        public bool Porticata(string strada)
        {
            foreach (var s in StradePorticate)
                if (s.Nome == strada) return true;
            return false;
        }

        /// <summary>Errori della configurazione; vuoto se va bene.</summary>
        public List<string> Errori()
        {
            var errori = new List<string>();
            if (LottiCentro.x > LottiCentro.y || LottiMura.x > LottiMura.y) errori.Add("i lotti vanno dal minimo al massimo");
            if (PianiCentro.x < 1 || PianiCentro.x > PianiCentro.y || PianiMura.x < 1 || PianiMura.x > PianiMura.y)
                errori.Add("i piani vanno da 1 in su, dal minimo al massimo");
            if (ProfonditaMinima > ProfonditaChiostro) errori.Add("le ali del chiostro sono meno profonde della profondità minima");
            return errori;
        }
    }
}
