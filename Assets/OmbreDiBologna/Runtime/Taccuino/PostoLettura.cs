using System;

namespace OmbreDiBologna
{
    /// <summary>
    /// Dove si trova un luogo del taccuino sulla pianta: l'id della sua scheda e il centro di uno dei suoi riferimenti. Una
    /// scheda con più riferimenti (le porte delle mura, per esempio) ha un posto per ognuno.
    /// </summary>
    [Serializable]
    public sealed class PostoLettura
    {
        public string Id = "";
        public UnityEngine.Vector2 Centro;

        public PostoLettura()
        {
        }

        public PostoLettura(string id, UnityEngine.Vector2 centro)
        {
            Id = id;
            Centro = centro;
        }
    }
}
