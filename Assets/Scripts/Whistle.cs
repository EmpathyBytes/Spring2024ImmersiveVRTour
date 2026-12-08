using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class Whistle : MonoBehaviour
{
    [SerializeField] private float firstDelay = 60f;
    [SerializeField] private float interval = 300f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        StartCoroutine(PlayRoutine());
    }

    private IEnumerator PlayRoutine()
    {
        yield return new WaitForSeconds(firstDelay);

        while (true)
        {
            audioSource.Play();
            yield return new WaitForSeconds(interval);
        }
    }
}