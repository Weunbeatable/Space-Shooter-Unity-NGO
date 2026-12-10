using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts.Core.Abilities.Effects
{
    public class HealthEffect : EffectStrategy
    {
        // if you want to heal use it that way otherwise use it for damage
        [SerializeField] int healthChange;
        public override void StartEffect(GameObject user, IEnumerable<GameObject> targets, Action Finished)
        {
            // may need rpc call to modify players health 
            foreach (var target in targets)
            {
               
                if (target.transform.parent != null && target.transform.parent.TryGetComponent<Health>(out Health shipHealth))
                {
                    Debug.Log("Changing the health of " + target.gameObject.name);
                    var health = shipHealth;
                    if (health)
                    {
                        if (healthChange < 0)
                        {
                            Debug.Log("Altering health for " + health.gameObject.name); 
                            healthChange = (int) MathF.Abs(healthChange);
                            health.TakeDamage(healthChange);
                        }
                        else
                        {
                            Debug.Log("Add a healing mechanic? ");
                        }
                    }
                }
            }
            Finished();
        }
    }
}