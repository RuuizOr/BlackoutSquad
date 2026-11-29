using UnityEngine;

public enum EstadoVehiculo { Avanzar, Disparar, PrepararEmbestida, Embestida, Aturdido }

// Mini-jefe tanque (nivel 2): persigue dentro de la arena, dispara obuses y embiste.
// Su frente está blindado (ver SaludEnemigo.proteccionFrontal): hay que darle por detrás,
// desde arriba o con granadas.
public class VehiculoMiniJefe : JefeBase
{
    [Header("Tanque")]
    [SerializeField] float velocidadAvance = 1.6f;
    [SerializeField] float velocidadEmbestida = 9.5f;
    [SerializeField] float distanciaPreferida = 6f;
    [SerializeField] float tiempoAvance = 2.2f;
    [SerializeField] int disparosPorTurno = 2;
    [SerializeField] float tiempoEntreDisparos = 0.8f;
    [SerializeField] float tiempoPreparacion = 0.8f;
    [SerializeField] float tiempoAturdido = 1.6f;
    [SerializeField] int dañoContacto = 30;
    [SerializeField] Vector2 cajaContacto = new Vector2(2.6f, 1.6f);

    [SerializeField] float duracionMaximaEmbestida = 2.5f; // seguro: ninguna embestida dura más que esto

    EstadoVehiculo estado = EstadoVehiculo.Avanzar;
    float contador;
    int disparosRestantes;
    float direccionEmbestida;
    float tiempoEmbestida;
    float xAnterior;
    float tiempoAtorado;
    int turnos;

    // Mitad del ancho real del tanque (el collider escalado). La embestida debe terminar al tocar la pared,
    // no a 2 unidades fijas de ella: el tanque mide ~2.4 de la orilla al centro y nunca llegaba a ese punto,
    // así que se quedaba empujando la pared para siempre, de espaldas y sin volver a disparar.
    float MedioAncho
    {
        get
        {
            Collider2D c = GetComponent<Collider2D>();
            return c != null ? c.bounds.extents.x : 1.5f;
        }
    }

    public override void Activar()
    {
        base.Activar();
        CambiarA(EstadoVehiculo.Avanzar, tiempoAvance);
    }

    void CambiarA(EstadoVehiculo nuevo, float espera)
    {
        estado = nuevo;
        contador = espera;
        tiempoEmbestida = 0f;
        tiempoAtorado = 0f;
        xAnterior = transform.position.x;
    }

    protected override void ActualizarIA()
    {
        contador -= Time.deltaTime;
        DañoPorContacto((Vector2)transform.position + Vector2.up * 0.8f, cajaContacto, dañoContacto);

        switch (estado)
        {
            case EstadoVehiculo.Avanzar:
                MirarAlJugador();
                float dx = Jugador.position.x - transform.position.x;
                float vx = Mathf.Abs(dx) > distanciaPreferida ? Mathf.Sign(dx) * velocidadAvance : 0f;
                Mover(vx);
                animador.Reproducir(vx != 0f ? "Mover" : "Idle");
                if (contador <= 0f)
                {
                    turnos++;
                    if (turnos % 2 == 0) { CambiarA(EstadoVehiculo.PrepararEmbestida, tiempoPreparacion); AudioManager.Sonar(Sfx.AlarmaJefe, 0.5f); }
                    else { CambiarA(EstadoVehiculo.Disparar, 0.3f); disparosRestantes = disparosPorTurno; }
                }
                break;

            case EstadoVehiculo.Disparar:
                Mover(0f);
                MirarAlJugador();
                animador.Reproducir("Idle");
                if (contador <= 0f)
                {
                    DispararBala(new Vector2(Lado, 0f), null, 1f);
                    AudioManager.Sonar(Sfx.CañonJefe);
                    CamaraSeguimiento.Sacudir(0.12f, 0.15f);
                    disparosRestantes--;
                    contador = tiempoEntreDisparos / Agresividad;
                    if (disparosRestantes <= 0) CambiarA(EstadoVehiculo.Avanzar, tiempoAvance);
                }
                break;

            case EstadoVehiculo.PrepararEmbestida:
                // Tiembla y parpadea como aviso
                Mover(0f);
                MirarAlJugador();
                transform.position += new Vector3(Random.Range(-0.03f, 0.03f), 0f, 0f);
                animador.Reproducir("Mover");
                if (contador <= 0f)
                {
                    direccionEmbestida = Lado;
                    CambiarA(EstadoVehiculo.Embestida, 0f);
                    CamaraSeguimiento.Sacudir(0.15f, 0.3f);
                }
                break;

            case EstadoVehiculo.Embestida:
                Mover(direccionEmbestida * velocidadEmbestida);
                animador.Reproducir("Mover");
                tiempoEmbestida += Time.deltaTime;

                // Termina al llegar a la orilla de la arena (contando el ancho real), al quedar frenado
                // contra una pared/obstáculo, o por tiempo máximo. Antes solo revisaba la orilla con un margen fijo.
                float margen = MedioAncho + 0.75f;
                bool llegoAlBorde = (direccionEmbestida > 0f && transform.position.x >= arenaMaxX - margen) ||
                                    (direccionEmbestida < 0f && transform.position.x <= arenaMinX + 1f + margen);
                tiempoAtorado = Mathf.Abs(transform.position.x - xAnterior) < 0.02f ? tiempoAtorado + Time.deltaTime : 0f;
                xAnterior = transform.position.x;
                bool frenado = tiempoEmbestida > 0.25f && tiempoAtorado > 0.12f;
                if (llegoAlBorde || frenado || tiempoEmbestida > duracionMaximaEmbestida)
                {
                    Mover(0f);
                    CamaraSeguimiento.Sacudir(0.3f, 0.3f);
                    AudioManager.Sonar(Sfx.ExplosionChica);
                    CambiarA(EstadoVehiculo.Aturdido, tiempoAturdido);
                }
                break;

            case EstadoVehiculo.Aturdido:
                // Queda de espaldas al jugador un momento: ¡oportunidad para dispararle atrás!
                Mover(0f);
                animador.Reproducir("Idle");
                if (contador <= 0f)
                {
                    MirarAlJugador(); // se voltea hacia el jugador y vuelve a atacar
                    CambiarA(EstadoVehiculo.Avanzar, tiempoAvance);
                }
                break;
        }

        // Nunca sale de la arena (usando su ancho real)
        float limite = MedioAncho + 0.2f;
        Vector3 p = transform.position;
        p.x = Mathf.Clamp(p.x, arenaMinX + 1f + limite, arenaMaxX - limite);
        transform.position = p;
    }

    void Mover(float vx)
    {
        if (rb != null) rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.8f, cajaContacto);
    }
}
