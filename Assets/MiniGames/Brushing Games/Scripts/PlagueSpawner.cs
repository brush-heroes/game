using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: PlagueSpawner.cs (clase PlaqueSpawner)
*
* Purpose: Al iniciar la escena, coloca una placa (Plaque) en cada diente configurado del minijuego lateral.
*
* Funciones en este archivo:
*   - Start: Instantiate(plaquePrefab) en cada Transform de teeth[].
*
* Referenciado desde:
*   - Escena BrushingGame: objetos de dientes con este spawner (Inspector).
*   - Tests/Editor/PlagueSpawnerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class PlaqueSpawner : MonoBehaviour
{
    public GameObject plaquePrefab;
    public Transform[] teeth;

    /*
    *FN********************************************************************************************************************
    *
    * void Start()
    *
    * Purpose: Instancia una placa dental en cada diente configurado, centrada en posición local cero.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Start()
    {
        foreach (Transform tooth in teeth)
        {
            GameObject plaque = Instantiate(plaquePrefab, tooth);
            plaque.transform.localPosition = Vector3.zero;
        }
    }
}
