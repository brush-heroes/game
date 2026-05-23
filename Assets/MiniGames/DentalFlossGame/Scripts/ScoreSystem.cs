using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/*
*MOD*******************************************************************************************************************
*
* ARCHIVO: ScoreSystem.cs
*
* Purpose: Singleton alternativo de puntaje con actualización de UI TMP; paralelo a GameManager.totalScore.
*          En el flujo principal del minijuego el puntaje lo gestiona GameManager; este componente se usa en tests.
*
* Funciones en este archivo:
*   - Awake, AddScore, UpdateScoreUI.
*
* Referenciado desde:
*   - Tests/Editor/ScoreSystemTests.cs
*
* Origin: Autoría propia.
*
* Documented by: Luis Felipe Gutiérrez Rodríguez
* Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
*
***********************************************************************************************************************
*/

public class ScoreSystem : MonoBehaviour
{
    public static ScoreSystem Instance;

    public int score = 0;
    public TextMeshProUGUI scoreText;

    /*
    *FN********************************************************************************************************************
    *
    * void Awake()
    *
    * Purpose: Asigna la instancia estática ScoreSystem.Instance al iniciar el componente.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void Awake()
    {
        Instance = this;
    }

    /*
    *FN********************************************************************************************************************
    *
    * public void AddScore(int amount)
    *
    * Purpose: Suma amount a score, refresca la UI y registra el valor en consola.
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    public void AddScore(int amount)
    {
        score += amount;
        UpdateScoreUI();
        Debug.Log("Score: " + score);
    }

    /*
    *FN********************************************************************************************************************
    *
    * void UpdateScoreUI()
    *
    * Purpose: Escribe el puntaje actual en scoreText con formato "Puntos: {score}".
    *
    * Origin: Autoría propia.
    *
    * Documented by: Luis Felipe Gutiérrez Rodríguez
    * Performed by: Equipo de tesis Brush Heroes, Pontificia Universidad Javeriana
    *
    ***********************************************************************************************************************
    */
    void UpdateScoreUI()
    {
        if (scoreText != null)
        {
            scoreText.text = "Puntos: " + score;
        }
    }
}