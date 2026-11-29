namespace OmbreDiBologna
{
    /// <summary>Le regole della guardia accecata dal fumo: non vede, non para, non attacca e non segue i richiami.</summary>
    public static class RegoleAccecamento
    {
        /// <summary>La visibilità del campo visivo, azzerata dagli occhi nella nube o da una nube sul raggio.</summary>
        public static float Visibilita(float visibilita, bool accecata, bool coperto) => accecata || coperto ? 0f : visibilita;

        /// <summary>Il colpo è frontale solo se la guardia non è accecata: accecata non para.</summary>
        public static bool Frontale(bool frontale, bool accecata) => frontale && !accecata;

        /// <summary>Accecata, la guardia non comincia né continua un attacco.</summary>
        public static bool PuoAttaccare(bool accecata) => !accecata;

        /// <summary>
        /// Accecata, la guardia non accetta il richiamo delle compagne: non vede dove andare, quindi resta a cercare
        /// intorno all'ultimo punto invece di correre dietro a una posizione che le viene riferita.
        /// </summary>
        public static bool AccettaRichiamo(bool accecata) => !accecata;
    }
}
