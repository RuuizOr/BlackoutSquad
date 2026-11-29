using UnityEngine;

public enum EstadoSoldado { Patrulla, Persecucion, Disparo, Regreso }

// Soldado terrestre (raso, con escudo o élite: mismo script, distintos valores en el prefab).
// Patrulla → detecta al jugador → persigue/dispara → lo pierde de vista → regresa a su puesto.
public class EnemigoSoldado : EnemigoBase
{
    [Header("Movimiento")]
    [SerializeField] float velocidadPatrulla = 1.2f;
    [SerializeField] float velocidadPersecucion = 2.4f;
    [SerializeField] float radioPatrulla = 2.5f;
    [SerializeField] float pausaEnBorde = 1f;

    [Header("Combate")]
    [SerializeField] float distanciaDisparo = 7f;
    [SerializeField] float distanciaMinima = 3f;        // no se acerca más que esto
    [SerializeField] float tiempoEntreRafagas = 1.6f;
    [SerializeField] int balasPorRafaga = 1;
    [SerializeField] float tiempoEntreBalas = 0.15f;
    [SerializeField] bool apuntaDirecto;                 // élite: apunta al jugador; los demás disparan recto
    [SerializeField] bool avanzaMientrasDispara;         // soldado con escudo: avanza cubierto
    [SerializeField] float tiempoParaOlvidar = 2.5f;
    [SerializeField] float rangoPerder = 13f;            // más lejos que esto, deja de perseguir al instante
    [SerializeField] float rangoEspalda = 4f;            // si el jugador está así de cerca a su espalda, se voltea
    [SerializeField] float tiempoReaccionGiro = 0.15f;   // tarda esto en voltearse (el de escudo es lento: se le puede flanquear)

    EstadoSoldado estado = EstadoSoldado.Patrulla;
    float origenX;
    float destinoPatrulla;
    float esperaBorde, contadorRafaga, contadorBala, tiempoSinVer;
    int balasRestantes;

    // Detector de atasco: si intenta caminar pero casi no se mueve, está trabado (esquina, escalón, otro enemigo)
    float xAnterior, tiempoAtorado;
    bool intentandoMoverse;
    float tiempoJugadorDetras;
    float sinPerseguir; // tras atorarse persiguiendo, se queda disparando un rato antes de volver a intentarlo

    protected override void Awake()
    {
        base.Awake();
        origenX = transform.position.x;
        destinoPatrulla = origenX + radioPatrulla;
        contadorRafaga = Random.Range(0.4f, 1.2f);
    }

    protected override void ActualizarIA()
    {
        RevisarAtasco();
        switch (estado)
        {
            case EstadoSoldado.Patrulla: Patrullar(); break;
            case EstadoSoldado.Persecucion: Perseguir(); break;
            case EstadoSoldado.Disparo: DispararAlJugador(); break;
            case EstadoSoldado.Regreso: Regresar(); break;
        }
    }

    void Patrullar()
    {
        if (JugadorVisible(rangoVision) || JugadorALaEspalda()) { estado = EstadoSoldado.Persecucion; return; }

        if (esperaBorde > 0f)
        {
            esperaBorde -= Time.deltaTime;
            Mover(0f);
            Animar("Idle");
            return;
        }
        if (Mathf.Abs(transform.position.x - destinoPatrulla) < 0.1f || !HaySueloAdelante())
        {
            destinoPatrulla = destinoPatrulla > origenX ? origenX - radioPatrulla : origenX + radioPatrulla;
            esperaBorde = pausaEnBorde;
            return;
        }
        MirarHacia(destinoPatrulla);
        Mover(velocidadPatrulla * Lado);
        Animar("Caminar");
    }

    void Perseguir()
    {
        if (!ActualizarMemoria()) return;
        GirarHaciaJugador();
        float dist = Mathf.Abs(Jugador.position.x - transform.position.x);
        if (dist <= distanciaDisparo)
        {
            estado = EstadoSoldado.Disparo;
            return;
        }
        // Al borde de una plataforma o frente a una pared ya no puede acercarse: dispara desde ahí
        // en lugar de quedarse parado (antes se quedaba atorado sin hacer nada).
        if (!HaySueloAdelante())
        {
            estado = EstadoSoldado.Disparo;
            return;
        }
        // Algo lo frena (otro soldado, un escalón): en lugar de caminar contra el obstáculo, dispara desde ahí
        if (tiempoAtorado > 0.5f)
        {
            estado = EstadoSoldado.Disparo;
            sinPerseguir = 2f;
            Mover(0f);
            return;
        }
        Mover(velocidadPersecucion * Lado);
        Animar("Caminar");
    }

    void DispararAlJugador()
    {
        if (!ActualizarMemoria()) return;
        GirarHaciaJugador();
        float dist = Mathf.Abs(Jugador.position.x - transform.position.x);

        // Se aleja demasiado: volver a perseguir (si puede caminar hacia él)
        if (sinPerseguir > 0f) sinPerseguir -= Time.deltaTime;
        if (dist > distanciaDisparo * 1.3f && HaySueloAdelante() && sinPerseguir <= 0f) { estado = EstadoSoldado.Persecucion; return; }

        // El soldado con escudo avanza mientras dispara, cubierto, hasta su distancia mínima
        bool avanzar = avanzaMientrasDispara && dist > distanciaMinima && HaySueloAdelante() && tiempoAtorado < 0.4f;
        Mover(avanzar ? velocidadPatrulla * Lado : 0f);

        // Ráfagas
        if (balasRestantes > 0)
        {
            contadorBala -= Time.deltaTime;
            if (contadorBala <= 0f)
            {
                Vector2 dir = apuntaDirecto ? DireccionAlJugador() : new Vector2(Lado, 0f);
                DispararBala(dir);
                balasRestantes--;
                contadorBala = tiempoEntreBalas;
            }
        }
        else
        {
            contadorRafaga -= Time.deltaTime * Agresividad;
            if (contadorRafaga <= 0f)
            {
                balasRestantes = balasPorRafaga;
                contadorBala = 0f;
                contadorRafaga = tiempoEntreRafagas * Random.Range(0.85f, 1.15f);
            }
        }
        Animar(avanzar ? "Caminar" : "Idle");
    }

    void Regresar()
    {
        if (DistanciaAlJugador() < rangoPerder && (JugadorVisible(rangoVision) || JugadorALaEspalda())) { estado = EstadoSoldado.Persecucion; return; }
        if (Mathf.Abs(transform.position.x - origenX) < 0.15f || !HaySueloAdelante() || tiempoAtorado > 0.6f)
        {
            estado = EstadoSoldado.Patrulla;
            destinoPatrulla = origenX + radioPatrulla;
            return;
        }
        MirarHacia(origenX);
        Mover(velocidadPatrulla * Lado);
        Animar("Caminar");
    }

    // Si no ve al jugador por un rato, lo olvida y regresa a patrullar.
    // Si el jugador sale de su rango (rangoPerder, ~13 unidades), lo pierde al instante.
    bool ActualizarMemoria()
    {
        if (Jugador == null || DistanciaAlJugador() > rangoPerder)
        {
            estado = EstadoSoldado.Regreso;
            tiempoSinVer = 0f;
            balasRestantes = 0;
            return false;
        }
        if (JugadorVisible(rangoVision * 1.2f)) tiempoSinVer = 0f;
        else tiempoSinVer += Time.deltaTime;
        if (tiempoSinVer > tiempoParaOlvidar)
        {
            estado = EstadoSoldado.Regreso;
            tiempoSinVer = 0f;
            return false;
        }
        return true;
    }

    bool HaySueloAdelante()
    {
        Vector2 origen = (Vector2)transform.position + new Vector2(Lado * 0.6f, 0.3f);
        bool suelo = Physics2D.Raycast(origen, Vector2.down, 1.2f, Capas.MascaraSuelo).collider != null;
        bool pared = Physics2D.Raycast((Vector2)transform.position + Vector2.up * 0.5f, new Vector2(Lado, 0f), 0.6f, Capas.MascaraSuelo).collider != null;
        return suelo && !pared;
    }

    // Se voltea hacia el jugador después de su tiempo de reacción
    void GirarHaciaJugador()
    {
        Transform j = Jugador;
        if (j == null) return;
        float dx = j.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.2f) return; // justo encima: no voltear como loco
        if (dx * Lado >= 0f) { tiempoJugadorDetras = 0f; return; }
        tiempoJugadorDetras += Time.deltaTime;
        if (tiempoJugadorDetras >= tiempoReaccionGiro)
        {
            MirarHacia(j.position.x);
            tiempoJugadorDetras = 0f;
        }
    }

    // El jugador está cerca y detrás de él (por ejemplo, después de saltarlo): debe voltearse
    bool JugadorALaEspalda()
    {
        Transform j = Jugador;
        if (j == null) return false;
        float dx = j.position.x - transform.position.x;
        bool detras = dx * Lado < 0f;
        return detras && Mathf.Abs(dx) < rangoEspalda && Mathf.Abs(j.position.y - transform.position.y) < 2.5f;
    }

    void Mover(float vx)
    {
        intentandoMoverse = Mathf.Abs(vx) > 0.01f;
        if (rb != null) rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
    }

    // Si lleva un rato intentando caminar sin avanzar, está trabado: en patrulla se da la vuelta
    void RevisarAtasco()
    {
        float x = transform.position.x;
        tiempoAtorado = intentandoMoverse && Mathf.Abs(x - xAnterior) < 0.005f ? tiempoAtorado + Time.deltaTime : 0f;
        xAnterior = x;
        if (estado == EstadoSoldado.Patrulla && tiempoAtorado > 0.5f)
        {
            destinoPatrulla = destinoPatrulla > origenX ? origenX - radioPatrulla : origenX + radioPatrulla;
            esperaBorde = pausaEnBorde * 0.5f;
            tiempoAtorado = 0f;
            Mover(0f);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 1.2f, rangoVision);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up, distanciaDisparo);
    }
}
