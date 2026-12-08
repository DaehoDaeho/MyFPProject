using System;
using UnityEngine;

public class UIShiftDemo : MonoBehaviour
{
    [SerializeField] private RectTransform sample;

    // Update is called once per frame
    void Update()
    {
        Vector2 position = sample.anchoredPosition;
        position.x = Mathf.MoveTowards(position.x, 0.0f, 60.0f * Time.deltaTime);
        sample.anchoredPosition = position;
    }
}
