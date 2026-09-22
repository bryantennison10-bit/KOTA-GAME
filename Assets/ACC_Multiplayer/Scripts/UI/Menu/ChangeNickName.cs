using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;

public class ChangeNickName : Singleton<ChangeNickName> {

	[SerializeField] GameObject Holder;
	[SerializeField] Button ApplyButton;
	[SerializeField] Button CancelButton;
	[SerializeField] TMP_InputField InputField;
	
	// Event triggered when nickname is changed
	public static event System.Action OnNicknameChanged;

	protected override void AwakeSingleton ()
	{
		if (!PlayerPrefs.HasKey (C.NickName))
		{
			Show ();
		}
		else
		{
			Holder.SetActive (false);
		}
		ApplyButton.onClick.AddListener (OnApplyNickname);
		CancelButton.onClick.AddListener (OnCancel);
	}

	public void Show ()
	{
		InputField.text = PlayerProfile.NickName;
		Holder.SetActive (true);
	}

	void OnApplyNickname ()
	{
		PlayerProfile.NickName = InputField.text;
		
		// Update Photon nickname if connected
		if (PhotonNetwork.IsConnected)
		{
			PhotonNetwork.NickName = InputField.text;
			Debug.Log($"[ChangeNickName] Updated Photon nickname to: {InputField.text}");
		}
		
		Holder.SetActive (false);
		
		// Trigger event to notify listeners (like InRoomUI)
		OnNicknameChanged?.Invoke();
	}

	void OnCancel ()
	{
		Holder.SetActive (false);
	}
}
