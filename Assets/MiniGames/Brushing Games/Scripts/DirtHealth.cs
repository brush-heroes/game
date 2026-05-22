using UnityEngine;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: DirtHealth.cs
*
* Purpose: Vida de una mancha de suciedad; al llegar a cero destruye el objeto y otorga puntos vía BrushingScoreManager.
*
* Funciones en este archivo:
*   - Start: inicializa currentHealth desde maxHealth.
*   - TakeDamage(int): resta vida y destruye si llega a 0.
*   - IsDead(): indica si ya no tiene vida.
*
* Referenciado desde:
*   - BrushCleaner.cs, BrushCircleDetector.cs: daño al cepillar.
*   - BrushDirt.cs: daño por contacto en zona correcta.
*   - Tests/Editor/DirtHealthTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class DirtHealth : MonoBehaviour
{
    public int maxHealth = 3;
    private int currentHealth;

    /*
    *FN********************************************************************************************************************
    *
    * public bool IsDead()
    *
    * Purpose: Indica si la suciedad ya no tiene puntos de vida restantes.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public bool IsDead()
    {
        return currentHealth <= 0;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void Start()
    *
    * Purpose: Inicializa la vida actual con el máximo configurado en el inspector.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Start()
    {
        currentHealth = maxHealth;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void TakeDamage(int amount)
    *
    * Purpose: Reduce la vida de la suciedad y destruye el objeto al llegar a cero, sumando puntaje si aplica.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void TakeDamage(int amount)
    {
        currentHealth -= amount;

        Debug.Log(gameObject.name + " vida: " + currentHealth);

        if (currentHealth <= 0)
        {
            // Otorgar puntos de limpieza en boca antes de eliminar el objeto
            if (BrushingScoreManager.Instance != null)
                BrushingScoreManager.Instance.AddPointsForMouthDirt();

            Destroy(gameObject);
        }
    }
}
