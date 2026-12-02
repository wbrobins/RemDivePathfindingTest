using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

public class TransitLighting : MonoBehaviour
{
    [SerializeField] Light sun;
    [SerializeField] Camera cam;
    [SerializeField] float nightFogDensity = 0.04f;
    [SerializeField] float fadeDuration = 8f;

    [Header("Night look")]
    [SerializeField] Color nightAmbient = new Color(0.04f, 0.05f, 0.09f);
    [SerializeField] Color nightFogColor = new Color(0.02f, 0.03f, 0.06f);
    [SerializeField] float nightSunIntensity = 0.05f;      //faint moonlight, 0 = none
    [SerializeField] float nightReflectionIntensity = 0.1f;

    //originals
    AmbientMode ambMode; Color ambLight, ambSky, ambEq, ambGround;
    float ambIntensity, reflIntensity, sunIntensity;
    bool fogOn; FogMode fogMode; Color fogColor; float fogDensity;
    CameraClearFlags clearFlags; Color camBg;

    void Start()
    {
        cam = Camera.main;
        ambMode = RenderSettings.ambientMode;
        ambLight = RenderSettings.ambientLight;
        ambSky = RenderSettings.ambientSkyColor;
        ambEq = RenderSettings.ambientEquatorColor;
        ambGround = RenderSettings.ambientGroundColor;
        ambIntensity = RenderSettings.ambientIntensity;
        reflIntensity = RenderSettings.reflectionIntensity;
        fogOn = RenderSettings.fog;
        fogMode = RenderSettings.fogMode;
        fogColor = RenderSettings.fogColor;
        fogDensity = RenderSettings.fogDensity;
        clearFlags = cam.clearFlags;
        camBg = cam.backgroundColor;
        sunIntensity = sun.intensity;

        //go dark
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = nightAmbient;
        RenderSettings.reflectionIntensity = nightReflectionIntensity;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = nightFogColor;
        RenderSettings.fogDensity = nightFogDensity;
        //cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = nightFogColor;
        sun.intensity = nightSunIntensity;
    }

    public void FadeToDay() => StartCoroutine(Fade());

    IEnumerator Fade()
    {
        // Resolve what the original ambient looks like as a flat color
        Color targetAmbient = ambMode == AmbientMode.Flat ? ambLight : ambSky;
        Color targetFogColor = fogOn ? fogColor : camBg;
        float targetFogDensity = fogOn ? fogDensity : 0f;

        float t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / fadeDuration);
            RenderSettings.ambientLight = Color.Lerp(Color.black, targetAmbient * ambIntensity, u);
            RenderSettings.reflectionIntensity = Mathf.Lerp(0f, reflIntensity, u);
            RenderSettings.fogColor = Color.Lerp(Color.black, targetFogColor, u);
            RenderSettings.fogDensity = Mathf.Lerp(nightFogDensity, targetFogDensity, u);
            cam.backgroundColor = Color.Lerp(Color.black, camBg, u);
            sun.intensity = Mathf.Lerp(0f, sunIntensity, u);
            yield return null;
        }

        // hand everything back exactly as authored
        RenderSettings.ambientMode = ambMode;
        RenderSettings.ambientLight = ambLight;
        RenderSettings.ambientSkyColor = ambSky;
        RenderSettings.ambientEquatorColor = ambEq;
        RenderSettings.ambientGroundColor = ambGround;
        RenderSettings.ambientIntensity = ambIntensity;
        RenderSettings.reflectionIntensity = reflIntensity;
        RenderSettings.fog = fogOn;
        RenderSettings.fogMode = fogMode;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;
        cam.clearFlags = clearFlags;       // skybox returns
        cam.backgroundColor = camBg;
        sun.intensity = sunIntensity;
    }
}