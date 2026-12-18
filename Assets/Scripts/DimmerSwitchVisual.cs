using System.Collections;
using UnityEngine;

/// <summary>
/// Visual feedback for the wall dimmer switch: a row of small LEDs that show the
/// current brightness level, plus a little rocker nudge on the paddle when pressed.
/// Driven by LightDimmer.
/// </summary>
public class DimmerSwitchVisual : MonoBehaviour
{
    [SerializeField] private Renderer[] leds;
    [SerializeField] private Transform paddle;

    [SerializeField] private Color ledOnColor = new Color(1f, 0.78f, 0.42f);
    [SerializeField] private float ledOnIntensity = 2.5f;
    [SerializeField] private float rockerAngle = 7f;

    private MaterialPropertyBlock block;
    private Quaternion paddleRest;
    private Coroutine nudge;

    private void Awake()
    {
        block = new MaterialPropertyBlock();
        if (paddle != null) paddleRest = paddle.localRotation;
    }

    /// <summary>level 0 = off (no LEDs lit) ... level N = N LEDs lit.</summary>
    public void SetLevel(int level, bool animate = true)
    {
        if (block == null) block = new MaterialPropertyBlock();

        for (int i = 0; i < leds.Length; i++)
        {
            if (leds[i] == null) continue;
            bool on = i < level;
            Color baseCol = on ? ledOnColor : new Color(0.16f, 0.15f, 0.13f);
            Color emis = on ? ledOnColor * ledOnIntensity : Color.black;
            leds[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor", baseCol);
            block.SetColor("_EmissionColor", emis);
            leds[i].SetPropertyBlock(block);
        }

        if (animate && paddle != null && isActiveAndEnabled)
        {
            if (nudge != null) StopCoroutine(nudge);
            nudge = StartCoroutine(Nudge());
        }
    }

    private IEnumerator Nudge()
    {
        Quaternion pressed = paddleRest * Quaternion.Euler(0f, 0f, rockerAngle);
        float t = 0f;
        while (t < 1f) { t += Time.deltaTime / 0.06f; paddle.localRotation = Quaternion.Slerp(paddleRest, pressed, t); yield return null; }
        t = 0f;
        while (t < 1f) { t += Time.deltaTime / 0.14f; paddle.localRotation = Quaternion.Slerp(pressed, paddleRest, t); yield return null; }
        paddle.localRotation = paddleRest;
        nudge = null;
    }
}
