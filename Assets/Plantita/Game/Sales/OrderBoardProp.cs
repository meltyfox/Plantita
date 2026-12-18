using UnityEngine;

namespace Plantita.Game.Sales
{
    /// <summary>
    /// The order board standing on the grass outside the glasshouse. Tapping it opens the Sell drawer, and a bubble
    /// over it says when an order can be filled. Its collider is what taps hit, so moving it is moving the GameObject.
    /// </summary>
    public sealed class OrderBoardProp : MonoBehaviour
    {
        [Tooltip("Where the ready bubble's tail points, above the board.")]
        [SerializeField] private Transform bubbleAnchor;

        public Vector3 BubblePosition => bubbleAnchor != null ? bubbleAnchor.position : transform.position;
    }
}
