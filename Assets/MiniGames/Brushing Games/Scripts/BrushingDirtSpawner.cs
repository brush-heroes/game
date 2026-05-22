using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: BrushingDirtSpawner.cs (clase BushingDirtSpawner)
*
* Purpose: Genera manchas de suciedad aleatorias dentro de un BoxCollider2D durante minijuegos laterales Outside/Inside.
*
* Funciones públicas en este archivo:
*   - StartSpawning(), StopSpawning(), ClearAll().
*   - Update (privado): temporizador de spawn mientras isActive.
*
* Referenciado desde:
*   - StageTimer.cs: outsideSpawnerRight/Left, insideSpawnerRight/Left (Start/Stop/Clear).
*   - Escena BrushingGame: referencias en StageTimer (Inspector).
*   - Tests/Editor/BrushingDirtSpawnerTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class BushingDirtSpawner : MonoBehaviour
{
    public GameObject dirtPrefab;
    public BoxCollider2D spawnArea;

    public int maxDirt = 5;
    public float spawnInterval = 1.5f;

    private float timer;
    private bool isActive = false;

    /*
    *FN********************************************************************************************************************
    *
    * void Update()
    *
    * Purpose: Acumula tiempo y genera suciedad periódicamente mientras el spawner está activo.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Update()
    {
        if (!isActive)
            return;

        timer += Time.deltaTime;

        if (timer >= spawnInterval)
        {
            TrySpawn();
            timer = 0f;
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * void TrySpawn()
    *
    * Purpose: Intenta crear una nueva mancha si no se alcanzó el máximo de hijos en el contenedor.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void TrySpawn()
    {
        if (transform.childCount >= maxDirt)
            return;

        SpawnDirt();
    }

    /*
    *FN********************************************************************************************************************
    *
    * void SpawnDirt()
    *
    * Purpose: Instancia un prefab de suciedad en una posición aleatoria dentro del área del collider.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void SpawnDirt()
    {
        Bounds bounds = spawnArea.bounds;

        float randomX = Random.Range(bounds.min.x, bounds.max.x);
        float randomY = Random.Range(bounds.min.y, bounds.max.y);

        Vector2 spawnPos = new Vector2(randomX, randomY);

        Instantiate(dirtPrefab, spawnPos, Quaternion.identity, transform);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StartSpawning()
    *
    * Purpose: Activa la generación periódica de suciedad y reinicia el temporizador.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StartSpawning()
    {
        isActive = true;
        timer = 0f;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void StopSpawning()
    *
    * Purpose: Detiene la generación de nuevas manchas sin destruir las existentes.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void StopSpawning()
    {
        isActive = false;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void ClearAll()
    *
    * Purpose: Elimina todas las manchas hijas instanciadas por este spawner.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void ClearAll()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }
}
