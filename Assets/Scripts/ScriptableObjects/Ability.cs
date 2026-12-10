using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

[CreateAssetMenu(fileName ="Ship_Ability", menuName = "ScriptableObjects/Ability")]
public class Ability : ActionItem
{
    [SerializeField] public TargetingStrategy targetingStrategy;
    [SerializeField] public FilterStrategy[] filterStrategies;
    [SerializeField] public EffectStrategy[] effectStrategies;
    public bool isSkillInUse; 
    public override void Use(GameObject user)
    {
        // annonymous function that wraps and passes same arguments along.
        // since lambda is taking new paramater (user) and its defined and created as an anoynmous function within the context
        // captures the variable without having to define a new class to store that variable and associate callbacks. 
        if(isSkillInUse == true) { return; }
        isSkillInUse = true;
        targetingStrategy.StartTargeting(user, (IEnumerable<GameObject> targets) => {
            TargetAquired(user, targets);
        });

    }

    private void  TargetAquired(GameObject user, IEnumerable<GameObject> targets)
    {

        Debug.Log("Target count " + targets.Count());
        /*foreach (var filterStrategy in filterStrategies)
        {
            targets = filterStrategy.Filter(targets);
        }*/

        foreach (var effect in effectStrategies)
        {
            // client id logic to find if the effect should include a certain object. Later when team based play is added may have a different setting. 
            effect.StartEffect(user, targets, EffectFinished);
        }

    }

    private void EffectFinished()
    {
        isSkillInUse = false;
    }

}
