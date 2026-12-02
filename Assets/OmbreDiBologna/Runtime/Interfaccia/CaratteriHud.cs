namespace OmbreDiBologna
{
    /// <summary>
    /// I caratteri che l'HUD può dover mostrare: all'avvio si scrivono in tutte le etichette che ricevono testo più
    /// tardi, così il font dinamico prepara una volta sola i glifi di ogni taglia e la prima battuta o il primo
    /// messaggio non fermano un fotogramma (nella build Web costavano circa 70 ms).
    /// </summary>
    public static class CaratteriHud
    {
        /// <summary>Lettere, accenti italiani e d'altre lingue, cifre, punteggiatura e simboli dei testi del gioco.</summary>
        public const string Tutti =
            "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz" +
            "0123456789 .,;:!?'’\"“”«»()-–—_/\\|&%$€°#@*+=<>[]{}…àèéìíòóùúÀÈÉÌÍÒÓÙÚ" +
            "âêîôûÂÊÎÔÛäëïöüÄËÏÖÜçÇñÑ";
    }
}
