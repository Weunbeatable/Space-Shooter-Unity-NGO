using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Scripts.Core.Abilities.Effects
{
    public class SpeedChangeEffect : EffectStrategy
    {
        //
        [SerializeField] float speedChange;
        [SerializeField] float speedAlterationTimerDuration;
        public override void StartEffect(GameObject user, IEnumerable<GameObject> targets, Action Finished)
        {
            // probably need to make an rpc call in order to modify players speed
            // these need to run on a timer. So there needs to eb a way to either activate a timer on the ships themseleves or have a coroutine running here so the
            // timer duration is only for a few seconds. Because there is a case where you don't hit the player with the nuke but they got slowed so the nuke shouldn't be 
            // what dictates them going back to normal speed. Same thing goes for a speed buff. 

            foreach (var target in targets)
            {
                PlayerMovement shipData;
                ThirdPersonControls shipThirdPersonData;
                Debug.Log("Name of target who's speed we will modify is " + target.gameObject.name);
                if (target.transform.parent != null && target.transform.parent.TryGetComponent<PlayerMovement>(out PlayerMovement playerMovement))
                {
                    shipData = playerMovement;// modify movement speed. 
                    Debug.Log("Changing speed of " + shipData.gameObject.name);
                    ModifyTopDownSpeed(shipData);
                }

                if (target.transform.parent != null && target.transform.parent.TryGetComponent<ThirdPersonControls>(out ThirdPersonControls thirdPersonControls))
                {
                    shipThirdPersonData = thirdPersonControls;
                    ModifyThirdPersonSpeed(shipThirdPersonData);
                }                
            }
            Finished ();
        }

        private void ModifyTopDownSpeed(PlayerMovement shipData)
        {
            if (shipData)
            {
                if (speedChange < 0)
                {
                    shipData.SetMovementSpeed(speedChange, speedAlterationTimerDuration);
                }
                else
                {
                    shipData.SetMovementSpeed(speedChange, speedAlterationTimerDuration);
                }
            }
        }

        private void ModifyThirdPersonSpeed(ThirdPersonControls shipThirdPersonData)
        {
            if (shipThirdPersonData)
            {
                if (speedChange < 0)
                {
                    shipThirdPersonData.SetThrustSpeed(speedChange, speedAlterationTimerDuration);
                }
                else
                {
                    shipThirdPersonData.SetThrustSpeed(speedChange, speedAlterationTimerDuration);
                }
            }
        }
    }
}