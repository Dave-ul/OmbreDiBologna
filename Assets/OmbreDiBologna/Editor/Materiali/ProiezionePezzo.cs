using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le coordinate di texture di un pezzo: la stessa regola per l'unione degli isolati e per i pezzi sciolti delle
    /// missioni. La matrice dello spazio è quella del corpo del pezzo, con la sua scala: i metri della proiezione sono
    /// metri veri. Fascia del trim sheet e riquadro dell'atlante non usano i metri.
    /// </summary>
    public static class ProiezionePezzo
    {
        public const float MargineAtlante = 1f / TextureMateriali.LatoPannelli;

        /// <summary>L'atlante della guida di stile, o null se la guida manca.</summary>
        public static AtlanteEdifici Atlante(ConfigMateriali stile) =>
            stile != null ? new AtlanteEdifici(stile.Riquadri, MargineAtlante) : null;

        /// <summary>
        /// Le coordinate del pezzo secondo il suo materiale; senza guida di stile restano quelle della mesh. La matrice è
        /// quella del corpo del pezzo, con la sua scala: i metri della proiezione sono metri veri.
        /// </summary>
        public static Vector2[] Uv(Vector3[] vertici, Vector3[] normali, Vector2[] uv, int[] triangoli, string materiale,
            Matrix4x4 spazioPezzo, ConfigMateriali stile, AtlanteEdifici atlante, int seme, bool primitiva, string riquadro = null,
            Vector2 sfalsamento = default, string fascia = null)
        {
            if (stile == null) return uv;
            switch (SceltaUv.Proiezione(materiale))
            {
                case TipoProiezione.Fascia:
                {
                    var scelta = TrimSheet.Trova(stile.Fasce, string.IsNullOrEmpty(fascia) ? SceltaUv.Fascia(materiale) : fascia);
                    var (punti, perNormali) = Trasforma(vertici, normali, spazioPezzo);
                    return TrimSheet.Fascia(scelta, punti, perNormali, SceltaUv.MetriTrimSheet);
                }
                case TipoProiezione.Atlante:
                    return ProiezioneAtlante.Riquadri(vertici, normali, triangoli, atlante,
                        string.IsNullOrEmpty(riquadro) ? SceltaUv.RiquadroFinestra(seme) : riquadro);
                case TipoProiezione.Diretta:
                    return uv;
                default:
                {
                    var superficie = SceltaUv.Superficie(materiale);
                    var metri = stile.MetriDi(superficie);
                    if (!primitiva && !SceltaUv.UvDaRicalcolare(uv)) return Sfalsa(Dividi(uv, metri), superficie, sfalsamento);
                    var (punti, perNormali) = Trasforma(vertici, normali, spazioPezzo);
                    return Sfalsa(ProiezioneUv.Scatola(punti, perNormali, triangoli, metri), superficie, sfalsamento);
                }
            }
        }

        /// <summary>Vertici e normali nello spazio del corpo del pezzo: la proiezione a scatola vuole i metri veri.</summary>
        static (Vector3[] vertici, Vector3[] normali) Trasforma(Vector3[] vertici, Vector3[] normali, Matrix4x4 matrice)
        {
            var punti = new Vector3[vertici.Length];
            var perNormali = new Vector3[normali.Length];
            var inversa = matrice.inverse.transpose;
            for (var i = 0; i < punti.Length; i++) punti[i] = matrice.MultiplyPoint3x4(vertici[i]);
            for (var i = 0; i < perNormali.Length; i++) perNormali[i] = inversa.MultiplyVector(normali[i]).normalized;
            return (punti, perNormali);
        }

        /// <summary>Lo scrostato prende la sfalsatura per casa, un numero intero di ripetizioni.</summary>
        static Vector2[] Sfalsa(Vector2[] uv, TipoSuperficie superficie, Vector2 sfalsamento)
        {
            if (superficie != TipoSuperficie.IntonacoScrostato || sfalsamento == Vector2.zero) return uv;
            var spostate = new Vector2[uv.Length];
            for (var i = 0; i < uv.Length; i++) spostate[i] = uv[i] + sfalsamento;
            return spostate;
        }

        /// <summary>Le UV in metri diventano ripetizioni della texture.</summary>
        static Vector2[] Dividi(Vector2[] uv, float metriPerRipetizione)
        {
            var divise = new Vector2[uv.Length];
            for (var i = 0; i < uv.Length; i++) divise[i] = uv[i] / metriPerRipetizione;
            return divise;
        }
    }
}
