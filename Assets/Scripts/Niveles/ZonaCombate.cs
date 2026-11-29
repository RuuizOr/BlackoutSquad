using System.Collections.Generic;
using UnityEngine;

// Zona de combate (estilo Metal Slug): al entrar el jugador se levanta una barrera adelante y no se
// puede avanzar hasta eliminar a los enemigos de la zona. Al despejarla, la barrera baja y aparece
// una recompensa (vida extra). Así una sección que antes se podía pasar corriendo exige pelear.
// En el mapa de texto se marca con '{' (inicio) y '}' (fin); la arma el ConstructorNiveles.
public class ZonaCombate : MonoBehaviour
{
    [SerializeField] GameObject barrera;             // pared al final de la zona (empieza desactivada)
    [SerializeField] SaludEnemigo[] enemigos;        // enemigos que hay que eliminar
    [SerializeField] GameObject prefabRecompensa;    // vida extra
    [SerializeField] float minX, maxX;

    bool iniciada, terminada;
    float siguienteAviso;

    void Start()
    {
        if (barrera != null) barrera.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D otro)
    {
        if (iniciada || otro.GetComponentInParent<JugadorMovimiento>() == null) return;
        iniciada = true;
        if (Vivos() == 0) { Terminar(); return; }
        if (barrera != null) barrera.SetActive(true);
        AudioManager.Sonar(Sfx.AlarmaJefe, 0.6f);
        CamaraSeguimiento.Sacudir(0.15f, 0.3f);
        if (HUD.Instancia != null) HUD.Instancia.MostrarAviso("¡EMBOSCADA!  ELIMINA A " + Vivos() + " ENEMIGOS", 2f);
        siguienteAviso = Time.time + 6f;
    }

    void Update()
    {
        if (!iniciada || terminada) return;
        int vivos = Vivos();
        if (vivos == 0) { Terminar(); return; }
        // Recordatorio de cuántos faltan (por si el jugador se queda esperando en la barrera)
        if (Time.time >= siguienteAviso && HUD.Instancia != null)
        {
            HUD.Instancia.MostrarAviso("FALTAN " + vivos + " ENEMIGOS", 1.5f);
            siguienteAviso = Time.time + 6f;
        }
    }

    int Vivos()
    {
        int n = 0;
        foreach (SaludEnemigo e in enemigos) if (e != null && !e.Muerto) n++;
        return n;
    }

    void Terminar()
    {
        terminada = true;
        if (barrera != null)
        {
            Efectos.Explosion(barrera.transform.position + Vector3.up * 1.5f, false);
            barrera.SetActive(false);
        }
        if (prefabRecompensa != null && JugadorMovimiento.Instancia != null)
        {
            Vector3 p = JugadorMovimiento.Instancia.transform.position + new Vector3(2f, 2f, 0f);
            p.x = Mathf.Clamp(p.x, minX + 1f, maxX - 1f);
            Instantiate(prefabRecompensa, p, Quaternion.identity);
        }
        if (HUD.Instancia != null) HUD.Instancia.MostrarAviso("¡ZONA DESPEJADA!  +1 VIDA", 2f);
        AudioManager.Sonar(Sfx.Checkpoint);
    }
}
