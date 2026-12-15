using UnityEngine;

namespace Metroidbrainia.Hand3DExperiment
{
    [CreateAssetMenu(menuName = "Metroidbrainia/Hand 3D/Actions/OK View")]
    public sealed class Hand3DOKViewAction : Hand3DGestureAction
    {
        public override bool CanBegin(Hand3DActionContext context, out string reason)
        {
            var view = context.Interactions != null ? context.Interactions.GetComponent<Hand3DOKView>() : null;
            reason = view != null ? view.EntryRejection(context) : "Missing Hand3DOKView on the rig.";
            return reason == null;
        }

        public override Run Begin(Hand3DActionContext context)
        {
            // Activate after the action dispatcher completes its configured events.
            context.Interactions.GetComponent<Hand3DOKView>().RequestEnter(context);
            return null;
        }
    }
}
