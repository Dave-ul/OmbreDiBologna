namespace OmbreDiBologna
{
    /// <summary>
    /// Un pezzo di dettaglio di una casa: i dati della mesh già nello spazio locale della casa (o del corpo d'angolo),
    /// il ruolo del materiale della guida di stile e, per l'atlante, il riquadro del disegno.
    /// </summary>
    public sealed class DettaglioMesh
    {
        public string Nome = string.Empty;
        public RuoloMateriale Ruolo;
        public string Riquadro = string.Empty;
        /// <summary>Vero per i pezzi sul tetto (comignolo, abbaino, coppi rialzati): non stanno sulla facciata.</summary>
        public bool SulTetto;
        /// <summary>Vero se il pezzo si vede solo da vicino (va nelle mesh dei dettagli); falso per la mesh di base.</summary>
        public bool Dettaglio = true;
        /// <summary>Vero per i pezzi sul muro del cortile (z negativi oltre la profondità).</summary>
        public bool SulCortile;
        public DatiMesh Dati = new();

        public int Triangoli => Dati.Triangoli.Count / 3;
    }
}
