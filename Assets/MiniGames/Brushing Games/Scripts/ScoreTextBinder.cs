using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: ScoreTextBinder.cs
*
* Purpose: Muestra en UI el puntaje actual suscribiéndose a BrushingScoreManager.ScoreChanged (TMP o Text legacy).
*
* Funciones en este archivo:
*   - Awake: autoasigna TMP_Text o Text del mismo objeto.
*   - OnEnable / OnDisable: suscripción a ScoreChanged.
*   - HandleScoreChanged(int): formatea con prefix y actualiza texto.
*
* Referenciado desde:
*   - Escena BrushingGame: componente en el texto de puntaje del Canvas (Inspector).
*   - BrushingScoreManager.cs: evento ScoreChanged.
*   - Tests/Editor/ScoreTextBinderTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class ScoreTextBinder : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreTextTMP;
    [SerializeField] private Text scoreTextLegacy;
    [SerializeField] private string prefix = "Score: ";

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Autoasigna referencias TMP o Text legacy en el mismo GameObject si no están enlazadas en el inspector.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void Awake()
    {
        if (scoreTextTMP == null)
            scoreTextTMP = GetComponent<TMP_Text>();

        if (scoreTextLegacy == null)
            scoreTextLegacy = GetComponent<Text>();
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnEnable()
    *
    * Purpose: Se suscribe a cambios de puntaje y pinta el valor actual al activarse el componente.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnEnable()
    {
        if (BrushingScoreManager.Instance != null)
        {
            BrushingScoreManager.Instance.ScoreChanged += HandleScoreChanged;
            HandleScoreChanged(BrushingScoreManager.Instance.CurrentScore);
        }
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void OnDisable()
    *
    * Purpose: Cancela la suscripción al gestor de puntaje para evitar callbacks tras desactivar el objeto.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void OnDisable()
    {
        if (BrushingScoreManager.Instance != null)
            BrushingScoreManager.Instance.ScoreChanged -= HandleScoreChanged;
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleScoreChanged(int score)
    *
    * Purpose: Actualiza el texto visible del puntaje con el prefijo configurado en TMP o UI legacy.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleScoreChanged(int score)
    {
        string value = prefix + score;

        if (scoreTextTMP != null)
            scoreTextTMP.text = value;

        if (scoreTextLegacy != null)
            scoreTextLegacy.text = value;
    }
}
