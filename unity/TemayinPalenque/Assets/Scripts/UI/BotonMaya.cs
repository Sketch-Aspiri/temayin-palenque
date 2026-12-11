using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Opcion de menu: se elige con raton, teclado (flechas / WASD + Enter) o mando.
/// Si tiene "cambiar" es una fila de ajuste: izquierda/derecha (o clic) cambian su valor.
/// </summary>
public class BotonMaya : Selectable, IPointerClickHandler, ISubmitHandler
{
    public Action alPulsar;
    public Action<int> cambiar;
    public Func<string> valor;
    public Graphic fondo, filo;
    public Image rombo;
    public Text etiqueta, textoValor;
    public RectTransform contenido;
    float brillo;
    bool elegido;

    public static bool SilenciarSiguiente;

    protected override void Awake()
    {
        base.Awake();
        transition = Transition.None;
        var n = navigation; n.mode = Navigation.Mode.Vertical; n.wrapAround = true; navigation = n;
    }

    public override void OnSelect(BaseEventData e)
    {
        base.OnSelect(e);
        if (!elegido && !SilenciarSiguiente) SonidoUI.Mover();
        SilenciarSiguiente = false;
        elegido = true;
    }

    public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); elegido = false; }

    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        if (interactable && EventSystem.current && EventSystem.current.currentSelectedGameObject != gameObject) Select();
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (!interactable || e.button != PointerEventData.InputButton.Left) return;
        Pulsar(e.position);
    }

    public void OnSubmit(BaseEventData e) { if (interactable) Pulsar(null); }

    void Pulsar(Vector2? punto)
    {
        brillo = 1f;
        if (cambiar != null)
        {
            int dir = 1;
            if (punto.HasValue && textoValor != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(textoValor.rectTransform, punto.Value, null, out var lp);
                if (lp.x < textoValor.rectTransform.rect.center.x - 20f) dir = -1;
            }
            cambiar(dir); SonidoUI.Mover(); Refrescar();
        }
        else { SonidoUI.Aceptar(); alPulsar?.Invoke(); }
    }

    public override void OnMove(AxisEventData e)
    {
        if (cambiar != null && (e.moveDir == MoveDirection.Left || e.moveDir == MoveDirection.Right))
        {
            cambiar(e.moveDir == MoveDirection.Left ? -1 : 1); SonidoUI.Mover(); Refrescar(); brillo = 0.6f;
            e.Use(); return;
        }
        base.OnMove(e);
    }

    public void Refrescar() { if (textoValor && valor != null) textoValor.text = $"<color=#E3B04B>‹</color>  {valor()}  <color=#E3B04B>›</color>"; }

    protected override void OnEnable() { base.OnEnable(); Refrescar(); }

    void Update()
    {
        bool sel = elegido && EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
        float dt = Time.unscaledDeltaTime;
        brillo = Mathf.MoveTowards(brillo, 0f, dt * 3f);
        float k = 1f - Mathf.Exp(-dt * 16f);
        if (fondo) fondo.color = Color.Lerp(fondo.color, sel ? EstiloMaya.A(Color.Lerp(EstiloMaya.Jade, EstiloMaya.OroClaro, brillo * 0.4f), 0.85f) : new Color(0, 0, 0, 0f), k);
        if (filo) filo.color = Color.Lerp(filo.color, sel ? EstiloMaya.A(EstiloMaya.Oro, 0.9f) : new Color(1, 1, 1, 0f), k);
        if (rombo)
        {
            rombo.color = Color.Lerp(rombo.color, sel ? EstiloMaya.Oro : new Color(1, 1, 1, 0f), k);
            rombo.rectTransform.localRotation = Quaternion.Euler(0, 0, sel ? Mathf.Sin(Time.unscaledTime * 3f) * 8f : 0f);
        }
        if (etiqueta) etiqueta.color = Color.Lerp(etiqueta.color, !interactable ? EstiloMaya.A(EstiloMaya.Piedra, 0.35f) : sel ? EstiloMaya.OroClaro : EstiloMaya.Piedra, k);
        if (contenido) contenido.anchoredPosition = Vector2.Lerp(contenido.anchoredPosition, new Vector2(sel ? 14f : 0f, 0f), k);
    }
}
