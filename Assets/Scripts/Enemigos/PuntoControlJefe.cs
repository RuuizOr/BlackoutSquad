using UnityEngine;

// Punto de control (objetivo final de la Misión 2). Es invulnerable mientras el tanque sigue vivo;
// cuando el ControladorNivel lo hace vulnerable, se defiende como un jefe:
//  - Ráfaga: tres disparos apuntados al jugador desde su cañón.
//  - Refuerzos: abre la compuerta y saca un soldado (como máximo 2 vivos a la vez).
// Entre ataques parpadea en rojo como aviso.
public class PuntoControlJefe : EnemigoBase
{
    [Header("Punto de control")]
    [SerializeField] GameObject prefabRefuerzo;       // soldado que sale por la compuerta
    [SerializeField] Transform puntoSalida;           // dónde aparece el refuerzo
    [SerializeField] int maxRefuerzosVivos = 2;
    [SerializeField] int balasPorRafaga = 3;
    [SerializeField] float tiempoEntreBalas = 0.25f;
    [SerializeField] float tiempoEntreAtaques = 2.4f;
    [SerializeField] float tiempoAviso = 0.6f;

    enum Estado { Esperando, Aviso, Rafaga, Refuerzos }

    Estado estado = Estado.Esperando;
    float contador;
    int restantes;
    int ataques;
    readonly System.Collections.Generic.List<SaludEnemigo> refuerzos = new System.Collections.Generic.List<SaludEnemigo>();
    SpriteRenderer[] renders;

    protected override void Awake()
    {
        base.Awake();
        renders = GetComponentsInChildren<SpriteRenderer>();
        contador = 1.5f;
    }

    protected override void ActualizarIA()
    {
        // Mientras el tanque viva, el punto de control solo espera
        if (salud.Invulnerable || Jugador == null) return;

        contador -= Time.deltaTime;
        switch (estado)
        {
            case Estado.Esperando:
                if (contador <= 0f) { estado = Estado.Aviso; contador = tiempoAviso; AudioManager.Sonar(Sfx.AlarmaJefe, 0.4f); }
                break;

            case Estado.Aviso:
                Parpadear(true);
                if (contador <= 0f)
                {
                    Parpadear(false);
                    ataques++;
                    LimpiarRefuerzos();
                    // Alterna ráfaga y refuerzos (si ya hay muchos soldados, solo dispara)
                    if (ataques % 2 == 0 && refuerzos.Count < maxRefuerzosVivos && prefabRefuerzo != null)
                    {
                        estado = Estado.Refuerzos;
                        contador = 0.2f;
                    }
                    else
                    {
                        estado = Estado.Rafaga;
                        restantes = balasPorRafaga;
                        contador = 0f;
                    }
                }
                break;

            case Estado.Rafaga:
                if (contador <= 0f)
                {
                    DispararBala(DireccionAlJugador());
                    AudioManager.Sonar(Sfx.CañonJefe, 0.5f);
                    restantes--;
                    contador = tiempoEntreBalas;
                    if (restantes <= 0) Esperar();
                }
                break;

            case Estado.Refuerzos:
                if (contador <= 0f)
                {
                    SacarRefuerzo();
                    Esperar();
                }
                break;
        }
    }

    void Esperar()
    {
        estado = Estado.Esperando;
        contador = tiempoEntreAtaques / Mathf.Max(0.5f, Agresividad);
    }

    void SacarRefuerzo()
    {
        Vector3 pos = puntoSalida != null ? puntoSalida.position : transform.position + Vector3.left * 2f;
        GameObject s = Instantiate(prefabRefuerzo, pos, Quaternion.identity, transform.parent);
        Efectos.Humo(pos + Vector3.up * 0.8f);
        AudioManager.Sonar(Sfx.AlarmaJefe, 0.3f);
        SaludEnemigo se = s.GetComponent<SaludEnemigo>();
        if (se != null) refuerzos.Add(se);
        // Que no suelte objetos ni dé tantos puntos (evita "granjear" refuerzos)
        SoltarObjeto drop = s.GetComponent<SoltarObjeto>();
        if (drop != null) Destroy(drop);
    }

    void LimpiarRefuerzos()
    {
        refuerzos.RemoveAll(r => r == null || r.Muerto);
    }

    void Parpadear(bool aviso)
    {
        if (renders == null) return;
        Color c = aviso && Mathf.FloorToInt(Time.time * 12f) % 2 == 0 ? new Color(1f, 0.45f, 0.45f) : Color.white;
        foreach (SpriteRenderer r in renders) if (r != null) r.color = c;
    }
}
