using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public Transform gearLever, steeringWheel;
    public Esp32UnityController esp32Controller;

    private bool gearInitialized;
    private bool isReverse = false;

    // Update is called once per frame
    void Update()
    {
        float steeringAngle = steeringWheel.eulerAngles.y;
        steeringAngle = signalizeAngle(steeringAngle, 90);

        float throttleValue = gearLever.localEulerAngles.z;
        Debug.Log($" Throttle Value ant: {throttleValue}");
        throttleValue = signalizeAngle(throttleValue, 46);
        Debug.Log($" Throttle Value des: {throttleValue}");

        float steeringInput = (float)(System.Math.Truncate(Mathf.Clamp(steeringAngle / 90f, -1f, 1f) * 100f) / 100f);
        // este quedo a la inversa xd
        float throttleInput = -1*(float)(System.Math.Truncate(Mathf.Clamp(throttleValue / 45f, -1f, 1f) * 100f) / 100f);
        Debug.Log($" Throttle Input: {throttleInput}");
        float throttlePower = Mathf.Abs(throttleInput);

        if (throttleInput != 0f && esp32Controller.IsReady)
        {
            bool reverse = throttleInput < 0f;
            if (!gearInitialized || reverse != isReverse)
            {
                esp32Controller.SetReverse(reverse);
                isReverse = reverse;
                gearInitialized = true;
            }
        }

        esp32Controller.SetControls(steeringInput, throttlePower);
    }

    float signalizeAngle(float angle, float maxAngle)
    {
        if (angle > maxAngle)
        {
            angle -= 360f;
        }
        return angle;
    }
}

