using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: InstructionPanelUI.cs
*
* Purpose: Panel modal de instrucciones con botón Continuar; muestra texto y ejecuta callback al confirmar.
*
* Funciones públicas en este archivo:
*   - Show(string message, Action onContinue), Hide().
*   - Awake, HandleContinueClicked (privados).
*
* Referenciado desde:
*   - CameraTestInput.cs: instrucciones de inicio, transiciones y fases (Show/Hide).
*   - Tests/Editor/InstructionPanelUITests.cs
*
* Origin: Autoría propia.
*
* Documented by: Carlos David Mercado Gallego
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class InstructionPanelUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject panelRoot;

    [Header("Text")]
    public TMP_Text instructionTextTMP;
    public Text instructionTextLegacy;

    [Header("Continue Button")]
    public Button continueButton;

    private Action currentOnContinue;

    /*
    *FN********************************************************************************************************************
    *
    * private void Awake()
    *
    * Purpose: Resuelve la raíz del panel si falta y enlaza el botón Continuar al manejador de clic.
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
        if (panelRoot == null)
            panelRoot = gameObject;

        if (continueButton != null)
            continueButton.onClick.AddListener(HandleContinueClicked);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void Show(string message, Action onContinue)
    *
    * Purpose: Muestra el panel con el texto de instrucción y guarda la acción a ejecutar al pulsar Continuar.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Show(string message, Action onContinue)
    {
        currentOnContinue = onContinue;

        if (instructionTextTMP != null)
            instructionTextTMP.text = message;
        else if (instructionTextLegacy != null)
            instructionTextLegacy.text = message;

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void Hide()
    *
    * Purpose: Oculta el panel de instrucciones desactivando su raíz en la jerarquía.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    /*
    *FN********************************************************************************************************************
    *
    * private void HandleContinueClicked()
    *
    * Purpose: Oculta el panel, invoca el callback registrado en Show y limpia la referencia pendiente.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Carlos David Mercado Gallego
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    private void HandleContinueClicked()
    {
        Action cb = currentOnContinue;
        currentOnContinue = null;
        Hide();
        cb?.Invoke();
    }
}
