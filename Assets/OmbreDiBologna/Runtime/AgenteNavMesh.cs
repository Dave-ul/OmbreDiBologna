using UnityEngine;
using UnityEngine.AI;

namespace OmbreDiBologna
{
    /// <summary>
    /// Nella build l'agente nativo nasce prima che la <c>NavMeshSurface</c> registri i suoi dati ("Failed to create agent because
    /// there is no valid NavMesh") e resta staccato: guardie, popolani e ser Anselmo stavano fermi. In editor non si vede perché i
    /// dati sono già caricati. Nello <c>Start</c>, dopo tutti gli <c>OnEnable</c>, chi non è sulla NavMesh si riaggancia.
    /// </summary>
    public static class AgenteNavMesh
    {
        public static void Riaggancia(NavMeshAgent agente)
        {
            if (agente == null || !agente.isActiveAndEnabled || agente.isOnNavMesh) return;
            agente.enabled = false;
            agente.enabled = true;
            if (!agente.isOnNavMesh)
                Debug.LogWarning($"{agente.name}: ancora fuori dalla NavMesh dopo il riaggancio, non camminerà.", agente);
        }
    }
}
