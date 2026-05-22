using UnityEngine;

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
