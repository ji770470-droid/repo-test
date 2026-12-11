using UnityEngine;

public class InfoTextTriggerFinder : MonoBehaviour
{
	private void Update()
	{
		if (!SemiFunc.PerSecond(5f, this) || !GameDirector.instance || GameDirector.instance.currentState != GameDirector.gameState.Main || !PlayerController.instance)
		{
			return;
		}
		PlayerAvatar playerAvatarScript = PlayerController.instance.playerAvatarScript;
		if (!playerAvatarScript || !playerAvatarScript.physGrabber || !playerAvatarScript.localCamera || playerAvatarScript.physGrabber.grabbed)
		{
			return;
		}
		Transform overrideTransform = playerAvatarScript.localCamera.GetOverrideTransform();
		if (!overrideTransform)
		{
			return;
		}
		RaycastHit[] array = Physics.RaycastAll(overrideTransform.position, overrideTransform.forward, 10f, LayerMask.GetMask("Triggers"), QueryTriggerInteraction.Collide);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			InfoTextTrigger component = raycastHit.transform.GetComponent<InfoTextTrigger>();
			if (!component)
			{
				continue;
			}
			Vector3 direction = overrideTransform.position - raycastHit.point;
			if (!(component.maxDistance >= direction.magnitude))
			{
				break;
			}
			int layerMask = (int)SemiFunc.LayerMaskGetPhysGrabObject() + LayerMask.GetMask("Default");
			if (Physics.OverlapSphere(raycastHit.point, 0.1f, layerMask).Length != 0)
			{
				break;
			}
			if (!Physics.Raycast(raycastHit.point, direction, out var hitInfo, direction.magnitude, layerMask))
			{
				component.Activate();
				break;
			}
			PlayerTumble componentInParent = hitInfo.collider.GetComponentInParent<PlayerTumble>();
			if ((bool)componentInParent && componentInParent.playerAvatar == playerAvatarScript)
			{
				component.Activate();
			}
			break;
		}
	}
}
