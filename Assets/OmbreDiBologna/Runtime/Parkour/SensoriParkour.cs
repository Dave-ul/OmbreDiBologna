using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Raggi della corsa libera: leggono la scena e passano i risultati alla logica pura
    /// (Ostacolo, SaltoTraTetti, RilevaBordo). Ignorano i livelli dati (Lucio, guardie e popolani) e i trigger.
    /// </summary>
    public sealed class SensoriParkour
    {
        /// <summary>Quanto sopra la quota da sondare partono i raggi verso il basso (m).</summary>
        const float MargineSonda = 0.05f;
        const float MargineSopraAtterraggi = 0.5f;
        const float MargineCapsula = 0.95f;

        readonly ConfigParkour config;
        readonly ConfigMovimento movimento;
        readonly int maschera;
        readonly List<Vector3> campioniSalto = new();
        readonly List<float> quoteOstacolo = new();

        /// <param name="ignorati">Maschera dei livelli che i raggi attraversano.</param>
        public SensoriParkour(ConfigParkour config, ConfigMovimento movimento, int ignorati)
        {
            this.config = config;
            this.movimento = movimento;
            maschera = Physics.DefaultRaycastLayers & ~ignorati;
        }

        /// <summary>Normale del terreno sotto i piedi, verso l'alto se non c'è niente.</summary>
        public Vector3 NormaleTerreno(Vector3 piedi) =>
            Raggio(piedi + Vector3.up * config.SondaTerreno, Vector3.down, 2f * config.SondaTerreno, out var terreno)
                ? terreno.normal
                : Vector3.up;

        /// <summary>Vero se poco più avanti il terreno finisce con un salto di almeno <see cref="ConfigParkour.CadutaMinimaSaltoAutomatico"/>.</summary>
        public bool BordoDavanti(Vector3 piedi, Vector3 avanti)
        {
            var anticipo = movimento.Raggio + config.AnticipoBordo;
            var ginocchia = piedi + Vector3.up * movimento.AltezzaGradino;
            if (Raggio(ginocchia, avanti, anticipo, out _)) return false;
            var lunghezza = movimento.AltezzaGradino + config.CadutaMinimaSaltoAutomatico;
            return !Raggio(ginocchia + avanti * anticipo, Vector3.down, lunghezza, out _);
        }

        /// <summary>Appoggi in avanti dal più vicino al più lontano, con <see cref="SaltoTraTetti.Vuoto"/> dove manca il tetto.</summary>
        public IReadOnlyList<Vector3> CampioniSalto(Vector3 piedi, Vector3 avanti)
        {
            campioniSalto.Clear();
            var sopra = config.SalitaMassima + MargineSopraAtterraggi;
            var lunghezza = sopra + config.DiscesaMassima;
            for (var d = config.DistanzaMinimaSalto; d <= config.DistanzaMassimaSalto; d += config.PassoCampioniSalto)
            {
                var origine = piedi + avanti * d + Vector3.up * sopra;
                var appoggio = Raggio(origine, Vector3.down, lunghezza, out var tetto) &&
                               Vector3.Angle(tetto.normal, Vector3.up) <= config.PendenzaAtterraggioMassima;
                campioniSalto.Add(appoggio ? tetto.point : SaltoTraTetti.Vuoto);
            }
            return campioniSalto;
        }

        /// <summary>Cerca davanti un ostacolo basso da volteggiare o da salire e dove si arriva.</summary>
        public bool Ostacolo(Vector3 piedi, Vector3 avanti, out TipoOstacolo tipo, out Vector3 arrivo, out float quotaCima)
        {
            tipo = TipoOstacolo.Nessuno;
            arrivo = piedi;
            quotaCima = piedi.y;
            var basso = piedi + Vector3.up * (config.AltezzaMinimaOstacolo + MargineSonda);
            if (!Raggio(basso, avanti, movimento.Raggio + config.PortataOstacolo, out var faccia)) return false;
            if (!FacciaDiFronte(faccia.normal, avanti)) return false;
            MisuraCime(faccia.point, piedi.y, avanti);
            quotaCima = quoteOstacolo[0];
            var baseOstacolo = QuotaDavantiAllaFaccia(faccia.point, piedi.y, avanti);
            var profondita = OmbreDiBologna.Ostacolo.Profondita(quoteOstacolo, config.PassoCampioniOstacolo,
                baseOstacolo + config.AltezzaMinimaOstacolo);
            tipo = OmbreDiBologna.Ostacolo.Classifica(quotaCima - baseOstacolo, profondita, config);
            if (tipo == TipoOstacolo.Nessuno) return false;
            var orizzontale = new Vector3(faccia.point.x, piedi.y, faccia.point.z);
            arrivo = tipo == TipoOstacolo.Volteggio
                ? orizzontale + avanti * (profondita + config.MargineVolteggio)
                : orizzontale + avanti * config.ProfonditaSalita + Vector3.up * (quotaCima - piedi.y);
            return CePostoPerIlCorpo(arrivo);
        }

        /// <summary>Spigolo di un muro senza Appiglio davanti alle mani, con un piano sopra.</summary>
        public bool Bordo(Vector3 mani, Vector3 avanti, out PresaAppiglio presa)
        {
            presa = default;
            if (!Raggio(mani, avanti, config.PortataBordo, out var muro)) return false;
            var rientro = Vector3.ProjectOnPlane(muro.normal, Vector3.up).normalized * config.RientroCima;
            var origine = new Vector3(muro.point.x, mani.y + config.SopraMani, muro.point.z) - rientro;
            if (!Raggio(origine, Vector3.down, config.SopraMani, out var cima)) return false;
            return RilevaBordo.Valuta(muro.point, muro.normal, cima.point, cima.normal, mani,
                muro.collider.GetInstanceID(), config, out presa);
        }

        bool FacciaDiFronte(Vector3 normale, Vector3 avanti)
        {
            var orizzontale = Vector3.ProjectOnPlane(normale, Vector3.up);
            if (orizzontale.sqrMagnitude < Mathf.Epsilon) return false;
            if (Vector3.Angle(normale, orizzontale) > config.InclinazioneMassimaMuro) return false;
            return Vector3.Angle(-orizzontale, avanti) <= config.AngoloOstacolo;
        }

        /// <summary>
        /// Quota del terreno appena davanti alla faccia: su una scala è il gradino prima, così due alzate
        /// non sembrano un muretto. Senza terreno vale la quota dei piedi.
        /// </summary>
        float QuotaDavantiAllaFaccia(Vector3 faccia, float quotaPiedi, Vector3 avanti)
        {
            var sopra = config.AltezzaMinimaOstacolo;
            var origine = new Vector3(faccia.x, quotaPiedi + sopra, faccia.z) - avanti * config.PassoCampioniOstacolo;
            return Raggio(origine, Vector3.down, sopra + movimento.AltezzaGradino, out var terreno) ? terreno.point.y : quotaPiedi;
        }

        void MisuraCime(Vector3 faccia, float quotaPiedi, Vector3 avanti)
        {
            quoteOstacolo.Clear();
            var passo = config.PassoCampioniOstacolo;
            var campioni = Mathf.CeilToInt(config.ProfonditaMassimaVolteggio / passo) + 1;
            var sopra = config.AltezzaMassimaOstacolo + MargineSonda;
            for (var i = 0; i < campioni; i++)
            {
                var punto = faccia + avanti * (passo * (i + 0.5f));
                var origine = new Vector3(punto.x, quotaPiedi + sopra, punto.z);
                quoteOstacolo.Add(Raggio(origine, Vector3.down, sopra, out var cima) ? cima.point.y : float.NegativeInfinity);
            }
        }

        bool CePostoPerIlCorpo(Vector3 piedi)
        {
            var raggio = movimento.Raggio * MargineCapsula;
            var basso = piedi + Vector3.up * (movimento.Raggio + movimento.Pelle + MargineSonda);
            var alto = piedi + Vector3.up * (movimento.AltezzaInPiedi - movimento.Raggio);
            return !Physics.CheckCapsule(basso, alto, raggio, maschera, QueryTriggerInteraction.Ignore);
        }

        bool Raggio(Vector3 origine, Vector3 direzione, float lunghezza, out RaycastHit colpo) =>
            Physics.Raycast(origine, direzione, out colpo, lunghezza, maschera, QueryTriggerInteraction.Ignore);
    }
}
