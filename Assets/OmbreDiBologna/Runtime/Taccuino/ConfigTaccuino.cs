using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le costanti del taccuino: ogni quanto si guarda se Lucio è arrivato a un luogo, quanto resta l'avviso della scoperta
    /// e quanto resta la riga "Oggi puoi vedere ..." a missione riuscita. L'asset lo crea il builder in Generati/Config.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config taccuino", fileName = "ConfigTaccuino")]
    public sealed class ConfigTaccuino : ScriptableObject
    {
        [Tooltip("Secondi tra un controllo dei luoghi vicini e il successivo (s).")]
        [Min(0.05f)] public float IntervalloScoperta = 0.5f;

        [Tooltip("Secondi che resta a schermo l'avviso \"Nel taccuino: ...\" quando si scopre un luogo.")]
        [Min(0.5f)] public float DurataAvviso = 3f;

        [Tooltip("Secondi che resta la riga \"Oggi puoi vedere ...\" dopo la battuta del conto di Nerina.")]
        [Min(1f)] public float SecondiRigaOggi = 6f;
    }
}
