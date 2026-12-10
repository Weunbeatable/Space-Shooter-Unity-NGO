using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using System;
using DG.Tweening;
using UnityEngine.InputSystem;


public class ThirdPersonControls : NetworkBehaviour
{
    [Header("input controller")]
    [Tooltip("The scriptable object for the game controls ")] [SerializeField] InputReader inputReader;
    [Header("General Setup Settings")]
    [Tooltip("How fast ship moves up and down based upon player input")][SerializeField] float controlSpeed = 20f;
    [Tooltip("control the x constraints for movement")][SerializeField] float xRange = 5f; // the range our player can move left and right
    [Tooltip("Control y constraints for movement")][SerializeField] float yRange = 7f;
    [SerializeField] private float inputDeadZone = 0.12f;

    [Header("Ship position based  Tuning for ship parent")]
    [Tooltip("position control of ship")][SerializeField] float positionPitchFator = -2f; // how much we affect the change in ship position upon using a control
    [Tooltip("adjust values to affect ships yaw position")][SerializeField] float positionYawFactor = -5f;
    [Tooltip("refernce to player rigidbody")][SerializeField] Rigidbody playerBody;
    [SerializeField] float defaultThrustValue = 10;
    [SerializeField] float ThrustValue = 10f;
    [SerializeField] float BrakeValue = 15f;

    [Header("pitch, yaw, and roll control aka X,Y,Z controls")]
    [Tooltip("Adjust to affect ships yaw movement")][SerializeField] float controlYawFactor = -10f;
    [Tooltip("adjust to controll the roll 'Z' factor of ship")][SerializeField] float controlRollFactor = -25f;
    [Tooltip("pitch control of ship")][SerializeField] float controlPitchFactor = -10f; // how much we see the pitch being affected by our mouse movement
    [SerializeField] private float yawRate = 90f;
    [SerializeField] private float pitchRate = 60f;
    Vector3 previousMovementInput;

    [Header("Ship child visual position/orientation")]
    [SerializeField] private Transform shipVisual;
    [SerializeField] private float maxRollAngle = 3f;
    [SerializeField] private float visualRotationSpeed = 6f;
    [SerializeField] private ParticleSystem boostVisual;

    [Header("ship flight spin settings")]
    private bool isSpinning;
    private Quaternion flightRotation;
    private float spinRollAngle;
    private Tween spinTween;

    [Header("Spin direction settings")]
    private Vector3 spinRightDirection;

    private float spinLateralAmount;
    private float spinProgress;
    private float spinBaseLateralVelocity;

    [SerializeField] private float spinDodgeSpeed = 20f;
    [SerializeField] private float spinDuration = 0.6f;

    [Header("Speed Values")]
    float alteredDuration;
    private bool speedAltered;
    private Quaternion startingVisualRotation; 

    [Header("Controls activation status")]
    [Tooltip("Value that helps determine if current control scheme is being used")][SerializeField] private bool UseControls;
    [Tooltip("Value that determines if user is intending to move with forward momentum.")][SerializeField] private bool IsBoosting;
    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        // setting visual for ship 
        ThrustValue = defaultThrustValue;
        startingVisualRotation = shipVisual.localRotation;
        inputReader.MoveEvent += HandleMove;
        inputReader.BoostFireEvent += BoostForward;
        PlayerMovement.OnThirdPersonEnter += ActivateControls;
        PlayerMovement.OnTopDownEnter += DeactivateControls;
        inputReader.SpinEvent += ActivateSpin;
    }



    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;

        inputReader.MoveEvent -= HandleMove;
        inputReader.BoostFireEvent -= BoostForward;
        PlayerMovement.OnThirdPersonEnter -= ActivateControls;
        PlayerMovement.OnTopDownEnter -= DeactivateControls;
        inputReader.SpinEvent -= ActivateSpin;
    }
    void Update()
    {
       
    }

    private void FixedUpdate()
    {
        if(UseControls == false) return;
        if (speedAltered == true)
        {
            alteredDuration -= Time.deltaTime;
            Debug.Log("Remaining Time " + alteredDuration);
        }
        if (alteredDuration <= 0f)
        {
            speedAltered = false;
        }
        ProcessTranslation();
        ProcessRotation();
        ProcessVisualRotation();
    }

    private void ProcessRotation()
    {
        if (!isSpinning)
        {
            // start ship from its current facing direction THEN rotate it until user inputs values
            float yaw = previousMovementInput.x * yawRate * Time.fixedDeltaTime;
            float pitch = -previousMovementInput.y * pitchRate * Time.fixedDeltaTime;

            Quaternion rotationDelta = Quaternion.Euler(pitch, yaw, 0f);

            flightRotation = Quaternion.Normalize(flightRotation * rotationDelta);
        }
        Quaternion rollRotation = Quaternion.AngleAxis(spinRollAngle, Vector3.forward);
        Quaternion finalRotation = flightRotation * rollRotation;
        playerBody.MoveRotation(finalRotation);
    }

    private void ProcessVisualRotation()
    {
        // purupose of this is to help match the visuals of the ship to the rotation on the parent
        float roll = -previousMovementInput.x * maxRollAngle;

        Quaternion targetRotation = startingVisualRotation * Quaternion.Euler(0f, 0f, roll);

        shipVisual.localRotation =
            Quaternion.Slerp(shipVisual.localRotation,
            targetRotation,
            visualRotationSpeed * Time.fixedDeltaTime);
    }

    private void ProcessTranslation()
    {

        if (isSpinning)
        {
            // track the spin progress 
            spinProgress += Time.fixedDeltaTime / spinDuration;

            spinProgress = Mathf.Clamp01(spinProgress);

            float lateralCurve = Mathf.Sin(spinProgress * Mathf.PI);

            float desitredExtraLateralVelocity = spinLateralAmount * spinDodgeSpeed * lateralCurve;

            float desiredLateralVelocity = spinBaseLateralVelocity + desitredExtraLateralVelocity;

            // use dot product to find out current lateral velocity
            float currentLateralVelocity =
                Vector3.Dot(playerBody.velocity, spinRightDirection);

            // take the right left/ right component

            float lateralVelocityChange = desiredLateralVelocity - currentLateralVelocity;

            playerBody.AddForce(spinRightDirection * lateralVelocityChange, ForceMode.VelocityChange);
            return;
        }


       // playerBody.position = new Vector3(clampedXPos, clampedYPos, playerBody.position.z);// this allows us to move the ship in 3D space hence vector3, clampedxpos restricts our left and right movement
        if(IsBoosting)
        {

            playerBody.velocity = playerBody.transform.forward  *ThrustValue;
        }
        else if(playerBody.velocity.magnitude > 0.1f) // as long as i'm still moving add a break force
            {
                Vector3 brakeForce = -playerBody.velocity.normalized;
                playerBody.AddForce(brakeForce * BrakeValue, ForceMode.Force);
            }
    }

    private void HandleMove(Vector2 movementInput)
    {
        //  previousMovementInput = movementInput;
        if (UseControls == false) { return; }
        // instead of using normalized vectors which ramp everything to one having a deadzone
        // will allow for users with stick drift to not be at a disadvantage and also make movement less harsh
        if(movementInput.magnitude < inputDeadZone)
        {
            previousMovementInput = Vector3.zero;
            return;
        }
        previousMovementInput = new Vector3(movementInput.x, movementInput.y, 0f);
    }

    private void ActivateControls()
    {
        // reset input values when entering third person to avoid the weird movement i was getting where I was bouncing
        // in and out of the third person field 
        previousMovementInput = Vector3.zero;
        IsBoosting = false;

        flightRotation = playerBody.rotation;

        spinRollAngle = 0f;

        //playerBody.velocity = Vector3.zero;
       // playerBody.angularVelocity = Vector3.zero;
        UseControls = true;
        
    }
    private void DeactivateControls()
    {
        UseControls = false;
        previousMovementInput = Vector3.zero;
        IsBoosting = false;
        if (this.gameObject.TryGetComponent<PlayerCameraSettings>(out PlayerCameraSettings cameraSettings))
        {
            cameraSettings.TriggerBoostCamera(false);
        }
        // playerBody.velocity = Vector3.zero;
        // playerBody.angularVelocity = Vector3.zero;
    }
    private void BoostForward(bool IsBoosting)
    {
        this.IsBoosting = IsBoosting; // should this be the first thing in the function call? 
        if (IsBoosting == true && UseControls == true)
        {
            boostVisual.Play();
          
        }
        if (this.gameObject.TryGetComponent<PlayerCameraSettings>(out PlayerCameraSettings cameraSettings))
        {
            if (IsBoosting == true && UseControls == true)
            {
                cameraSettings.TriggerBoostCamera(true);

            }
            else
            {
                cameraSettings.TriggerBoostCamera(false);
            }
        }

    }

    private void ActivateSpin()
    {
        if(!UseControls || isSpinning) { return; }

        Vector2 spinInput = Vector2.ClampMagnitude(new Vector2(
            previousMovementInput.x,
            previousMovementInput.y), 1f);
        float rawLateral = spinInput.x;


        // weightier analog response. 
        spinLateralAmount = Mathf.Sign(rawLateral) * Mathf.Pow(Mathf.Abs(rawLateral), 0.65f);

        // get stable ship=relative right direction
        spinRightDirection = flightRotation * Vector3.right;

        // get current speed along left/right axis
        spinBaseLateralVelocity =  Vector3.Dot(playerBody.velocity, spinRightDirection);

        spinProgress = 0f;
        spinRollAngle = 0f;
        float turnValue;

        if (Mathf.Abs(spinLateralAmount) > 0.1f)
        {
            turnValue = Mathf.Sign(spinLateralAmount);
        }
        else
        {
            // no horizontal input doesn't atter roll direction
            turnValue = 1f;
        }


        isSpinning = true;

        spinTween = DOTween.To(() =>spinRollAngle, value => spinRollAngle = value, 
            360f * turnValue, spinDuration).SetEase(Ease.OutSine).SetUpdate(UpdateType.Fixed).OnComplete(()  =>{ spinRollAngle = 0f; spinProgress = 0f; isSpinning = false; IsBoosting = true; });

        
    }



    public float GetSpinDuration() => spinDuration;
    public void SetThrustSpeed(float speed, float durationOfEffect)
    {

        // setup client rpc params
        ClientRpcParams clientRpc = new ClientRpcParams
        {
            // send params to targeted client in this case i'm getting the target based off thier Id
            Send = new ClientRpcSendParams
            {
                TargetClientIds = new ulong[]
                {
                    OwnerClientId,
                }
            }
        };

        ModifyClientSpeedValuesClientRpc(speed, durationOfEffect, clientRpc);
    }

    [ClientRpc]
    private void ModifyClientSpeedValuesClientRpc(float speed, float duration, ClientRpcParams clientRpc)
    {
        ThrustValue = ThrustValue / Mathf.Abs( speed);
        alteredDuration = duration;
        speedAltered = true;
    }

}
