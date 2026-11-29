namespace OmbreDiBologna
{
    /// <summary>
    /// L'accecamento di una guardia: finché gli occhi stanno nella nube non vede, e per
    /// <see cref="ConfigAttrezzi.Nube"/> secondi dopo esserne uscita gli resta il residuo.
    /// </summary>
    public sealed class StatoAccecamento
    {
        float accecataFinoA = float.NegativeInfinity;

        /// <summary>Vero finché l'accecamento (dentro la nube o il suo residuo) non è finito.</summary>
        public bool Accecata(float ora) => ora < accecataFinoA;

        /// <summary>Un fotogramma della guardia: dentro la nube il residuo si rinnova da adesso.</summary>
        public void Aggiorna(bool occhiNellaNube, float ora, ConfigAttrezzi config)
        {
            if (!occhiNellaNube) return;
            var fino = ora + config.Nube.AccecamentoResiduo;
            if (fino > accecataFinoA) accecataFinoA = fino;
        }
    }
}
