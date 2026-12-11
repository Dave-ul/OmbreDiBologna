using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'ultimo bersaglio dell'epilogo: alla porta delle mura se Lucio parte con i fratelli, sul tetto del casotto dei
    /// tintori se resta con Nerina. Ascolta i nodi del dialogo finale e sposta il <see cref="LuogoMissione"/> appena la
    /// scelta è stata letta, così quando l'obiettivo si accende il posto è già quello giusto.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DestinoEpilogo : MonoBehaviour
    {
        [SerializeField] LuogoMissione destino;
        [SerializeField] Vector3 allaPorta;
        [SerializeField] Vector3 suiTetti;
        [SerializeField] string dialogoAlto = RegoleEpilogo.DialogoAlto;
        [SerializeField] string dialogoBasso = RegoleEpilogo.DialogoBasso;

        RegistaDialoghi regista;

        public void Imposta(LuogoMissione destino, Vector3 allaPorta, Vector3 suiTetti)
        {
            this.destino = destino;
            this.allaPorta = allaPorta;
            this.suiTetti = suiTetti;
        }

        void Start()
        {
            regista = FindAnyObjectByType<RegistaDialoghi>();
            if (regista != null) regista.NodoRaggiunto += SuNodo;
            // Se il dialogo non arriva (missione ripresa da un salvataggio), si resta sui tetti: è la scelta di Nerina.
            Posa(suiTetti);
        }

        void OnDestroy()
        {
            if (regista != null) regista.NodoRaggiunto -= SuNodo;
        }

        void SuNodo(string dialogo, string nodo)
        {
            if (!string.Equals(dialogo, dialogoAlto, StringComparison.Ordinal) &&
                !string.Equals(dialogo, dialogoBasso, StringComparison.Ordinal)) return;
            if (!string.Equals(nodo, RegoleEpilogo.NodoParti, StringComparison.Ordinal) &&
                !string.Equals(nodo, RegoleEpilogo.NodoResta, StringComparison.Ordinal)) return;
            Posa(RegoleEpilogo.Destino(RegoleEpilogo.Esito(nodo), allaPorta, suiTetti));
        }

        void Posa(Vector3 punto)
        {
            if (destino != null) destino.transform.position = punto;
        }
    }
}
