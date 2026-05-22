using UnityEngine;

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
