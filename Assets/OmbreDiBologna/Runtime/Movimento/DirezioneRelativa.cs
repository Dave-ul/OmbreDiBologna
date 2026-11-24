using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Converte il comando di movimento (x destra, y avanti) nel piano del mondo, rispetto alla telecamera.</summary>
    public static class DirezioneRelativa
    {
        public static Vector3 DaTelecamera(Vector2 comando, float imbardataTelecamera)
        {
            var locale = Vector3.ClampMagnitude(new Vector3(comando.x, 0f, comando.y), 1f);
            return Quaternion.Euler(0f, imbardataTelecamera, 0f) * locale;
        }
    }
}
