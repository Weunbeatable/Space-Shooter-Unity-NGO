using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/*
 based of the course you click a UI button to trigger the activation of a skill then you click again to set 
the position of targetting. Because the nature of skill usage is different (click  trigger on keybaord or gamepad)
That is what starts the targetting but clicking it again also triggers the position where the targetting ends
because of this The state needs to be tracked at all times and data passed in needs to be handled a little
differently. 
 */
public class DelayedTargeting : TargetingStrategy
{
    [SerializeField] GameObject cursorObject;
    [SerializeField] GameObject targetObject;
    [SerializeField] private Vector2 cursorHotspot;
    [SerializeField] private InputReader inputReader;
    [SerializeField] private bool hasTargettingStarted;
    [SerializeField] private GameObject playerReference;
    [SerializeField] private LayerMask layerMask;
    [SerializeField] private float areaAffectRadius;

    [Header("Controller values")]
    private Vector2 controllerAim;
    [SerializeField] private float controllerAimSpeed = 1.5f; // will want to expose this in the menu for adjustment

    private float smoothSpeed = 5.0f; 

    Vector3 previousMovementInput;
    Vector3 cursorObjectStartPos = new Vector3(0, 0, 0);
    private bool hasFinihedTargeting;
    private Camera mainCamera;
    private bool IsUsingGamepad;

    [Header("Sphere Collider values for memeory management")]
    // based off unity documentation example 
    // Declare hitColliders as a reusable field.
    private Collider[] hitColliders;

    // Set the maximum number of colliders that can be detected at once.
    private const int maxColliders = 30;

    [SerializeField] private const int radiusOfEffect = 20;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) { return; }


        //  inputReader.UseAbilityEvent += AttemptToUseAbility;

    }



    private void LateUpdate()
    { if (!IsOwner) { return; }
        if(mainCamera == null)
        {
            mainCamera = Camera.main;

//if(mainCamera == null) return;
        }
    } 

     private void UpdateControllerAim(Vector2 controlStickInputs)
    {
        const float deadZone = 0.1f; // account for controller offset

        if (controlStickInputs.magnitude < deadZone)
        {
            controlStickInputs = Vector2.zero;
        }

        controllerAim += (controlStickInputs) * controllerAimSpeed * Time.deltaTime ;

        controllerAim.x = Mathf.Clamp(controllerAim.x, -1f, 1f); // set boundaries for how far left and right inputs can be read at
        controllerAim.y = Mathf.Clamp(controllerAim.y, -1f, 1f);
    }

    private void ThirdPersonAimingController(Vector2 stickInput)
    {
        UpdateControllerAim(stickInput);
        applyNormalizedThirdPersonAim(controllerAim);
    }
    private void applyNormalizedThirdPersonAim(Vector2 normalizedAim)
    {
        float xpos = normalizedAim.x ;

        float ypos = normalizedAim.y ;
        Vector3 targetPosition = new Vector3(xpos, ypos, 0f);

        cursorObject.transform.position = Vector2.Lerp(playerReference.transform.position, targetPosition, smoothSpeed * Time.deltaTime);
   
    }
    private void ThirdPersonAimControlMouse(Transform markerTransform)
    {
        float moveSpeed = 34f;

        // movement should be based on rotation instead of keeping the original vector
        // this way we can move properly when we rotate and not have a case where 
        // if rotated at 45 we still move along original vector (so moving right) etc.
        Vector3 moveVector = markerTransform.forward * previousMovementInput.y + markerTransform.right * previousMovementInput.x;
        markerTransform.position += moveVector * moveSpeed * Time.deltaTime;

    }

    public override void StartTargeting(GameObject user, Action<IEnumerable<GameObject>> finished)
    {
        hasTargettingStarted = true;
        ShipPlayer player = user.GetComponent<ShipPlayer>();
        Debug.Log("Advanced targeting has started");
        player.StartCoroutine(Targeting(user, player, finished));
    }
    private void InputReader_PrimaryFireEvent(bool obj)
    {
       // if (!IsOwner) { return; }
        Debug.Log("Firing Payload!!!");
      //  if (hasTargettingStarted == false) { return; } // no need to even try setting cursor target because targetting has not started, Access to this script should not have started but in some strange scenario it does don't trigger anything
        hasTargettingStarted = false;
    }

    //PROBLEM IS CALLING ABILITY BUTTON AGAIN WOULD FIRE THE COROUTINE AGAIN, IN THIS SCRIPT CAN JUST PROCESS INPUT READER SO WAIT FO RPLAYER TO PRESS FIRE BUTTON 
    private IEnumerator Targeting(GameObject user, ShipPlayer shipPlayer, Action<IEnumerable<GameObject>> finished)
    {
        hitColliders = new Collider[maxColliders];
        Debug.Log("Hit colliders limit is " + hitColliders.Length);
        playerReference = user;
        PlayerMovement playerMovement;
        ThirdPersonControls thirdPersonControls;
        PlayerAiming playerAiming;
        ProjectileLauncher projectileLauncher;
        EnablePlayerControls(user, out playerMovement, out thirdPersonControls, out playerAiming, out projectileLauncher);

        user.GetComponent<AbilitySlot>().inputReader.PrimaryFireEvent += InputReader_PrimaryFireEvent;
        user.GetComponent<AbilitySlot>().inputReader.MoveEvent += HandleMove;
        // generate crosshair visual and update camera
        GameObject PayloadIndicator = Instantiate(cursorObject, playerReference.transform.position, Quaternion.identity);
        targetObject = PayloadIndicator;
        //TODO cache the current look at and follow targets so that when resetting the value its not lost. especially for 3rd person. 
        shipPlayer.AssignAbilityLookTarget(targetObject.transform, targetObject.transform);
        shipPlayer.SetAbilityPriority(19);

        //allow player to use controls 
        while (hasTargettingStarted == true)
        {


            ThirdPersonAimControlMouse(targetObject.transform);
            //set cursor moving logic

            // need to pass the position data to effect so the payload can actually drop from the sky 
            // TODO:
            // ADD AN EVENT TO TRIGGER THE EFFECT.
            // Check # of targets in sphere.

            yield return null; // wait till next frame
        }
        // One more check for targets. So only targets in field take the damage. 
        finished(GetGameObjectsInRadius());
        targetObject = null;
        Destroy(PayloadIndicator);
        Debug.Log("Player can now go back to moving normally ");
        shipPlayer.SetAbilityPriority(10);
        ReEnablePlayerControls(playerMovement, thirdPersonControls, playerAiming, projectileLauncher);

        user.GetComponent<AbilitySlot>().inputReader.PrimaryFireEvent -= InputReader_PrimaryFireEvent;
        user.GetComponent<AbilitySlot>().inputReader.MoveEvent -= HandleMove;


    }

    private static void EnablePlayerControls(GameObject user, out PlayerMovement playerMovement, out ThirdPersonControls thirdPersonControls, out PlayerAiming playerAiming, out ProjectileLauncher projectileLauncher)
    {
        if (user.TryGetComponent<PlayerMovement>(out playerMovement))
        {
            Debug.Log("Sucessfully retrieved player contols");
            playerMovement.enabled = false;
        }
        if (user.TryGetComponent<ThirdPersonControls>(out thirdPersonControls))
        {
            thirdPersonControls.enabled = false;
        }
        if (user.TryGetComponent<PlayerAiming>(out playerAiming))
        {
            Debug.Log("Obtained player aiming controls");
            playerAiming.enabled = false;
        }
        if (user.TryGetComponent<ProjectileLauncher>(out projectileLauncher))
        {
            projectileLauncher.enabled = false;
        }
    }

    private IEnumerable<GameObject> GetGameObjectsInRadius()
    {
        //TODO: USE OVERLAPSPHERENONALLOC FOR PERFORMANCE this is an online game btw
  

        // Reuse the pre-allocated array for Physics.OverlapSphereNonAlloc.
        int numColliders = Physics.OverlapSphereNonAlloc(targetObject.transform.position, radiusOfEffect, hitColliders);
        Debug.Log("Num of colliders is " + numColliders);
        Collider[] copyHitColliders;
        copyHitColliders = new Collider[numColliders]; // clear out the array each time to prevent duplicates 
       
        for (int z = 0; z < numColliders; z++)
        {
            copyHitColliders[z] = hitColliders[z];
            Debug.Log("Collider was " + copyHitColliders[z].gameObject.name);
        }
        
        // Iterate through detected colliders and send the AddDamage message.
        for (int i = 0; i < numColliders; i++)
        {
           yield return copyHitColliders[i].gameObject;
        }
        // after adding the object need to clear list, safe to clear the list at this point. 

        for (int j = 0; j < numColliders; j++)
        {
            hitColliders[j] = null;
        }
    }
    private Ray GetShipRay()
    {
        return Camera.main.ScreenPointToRay(targetObject.transform.position);
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) { return; }
    }

    private void HandleMove(Vector2 movementInput)
    {
        previousMovementInput = new Vector3(movementInput.x, movementInput.y, 0f).normalized;

    }
    private static void ReEnablePlayerControls(PlayerMovement playerMovement, ThirdPersonControls thirdPersonControls, PlayerAiming playerAiming, ProjectileLauncher projectileLauncher)
    {
        playerMovement.enabled = true;
        playerAiming.enabled = true;
        projectileLauncher.enabled = true;
        thirdPersonControls.enabled = true;
    }


}
