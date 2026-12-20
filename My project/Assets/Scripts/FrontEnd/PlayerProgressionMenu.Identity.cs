// Mục đích tệp: thành phần người chơi tiến trình menu Identity.
// Nhóm chức năng: xây dựng giao diện, menu và điều hướng người chơi. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using System;
using PickleVerse.Multiplayer;
using PickleVerse.Services;
using PickleVerse.Services.Api;
using PickleVerse.Settings;
using TMPro;
using UnityEngine;

namespace PickleVerse.FrontEnd
{
    public sealed partial class PlayerProgressionMenu
    {
        UiParts rename;
        RectTransform renameDialog;
        TMP_InputField renameInput;
        bool savingIdentity;
        float identityNoticeUntil;

        /// <summary>Connect the copy button and the rename sheet.</summary>
        void BindIdentity()
        {
            panel.Click("Copy Id", () =>
            {
                var id = AccountRuntime.Ensure().Account.Profile?.UserId.ToString("N");
                if (string.IsNullOrEmpty(id)) return;
                GUIUtility.systemCopyBuffer = id;
                Notice("Đã sao chép mã người chơi");
            });
            panel.Click("Edit Name", OpenRename);
            rename = panel.Part("Rename Player");
            renameDialog = (RectTransform)rename.transform;
            renameInput = rename.Get<TMP_InputField>("Name Input");
            renameInput.onValueChanged.AddListener(text => rename.Text("Name Count", $"{text.Trim().Length} / 18"));
            rename.Click("Save", SaveRename);
            rename.Click("Cancel", CloseRename);
        }
        void Notice(string message)
        {
            panel.Text("Copy Notice", message);
            panel.Show("Player Id", false);
            panel.Show("Copy Id", false);
            identityNoticeUntil = Time.unscaledTime + 3;
        }
        bool CanRename => AccountRuntime.Ensure().Account.IsSignedIn && (!MultiplayerApp.Instance || MultiplayerApp.Instance.CanChangeLocalProfile);
        /// <summary>Refresh the identity actions.</summary>
        void RefreshIdentityActions()
        {
            panel.Press("Edit Name").interactable = !savingIdentity && CanRename;
            if (Time.unscaledTime < identityNoticeUntil) return;
            panel.Text("Copy Notice", "");
            panel.Show("Player Id", true);
            panel.Show("Copy Id", true);
        }
        /// <summary>Open the rename.</summary>
        void OpenRename()
        {
            if (!CanRename || savingIdentity) return;
            renameInput.text = AccountRuntime.Ensure().Account.Profile.PlayerName;
            rename.Text("Name Error", "");
            renameDialog.gameObject.SetActive(true);
            renameInput.Select();
        }
        void CloseRename() => renameDialog.gameObject.SetActive(false);
        void RenameBusy(bool busy)
        {
            savingIdentity = busy;
            rename.Press("Save").interactable = rename.Press("Cancel").interactable = renameInput.interactable = !busy;
        }
        /// <summary>Save the rename.</summary>
        async void SaveRename()
        {
            if (savingIdentity || !CanRename) return;
            string name = renameInput.text.Trim();
            if (name.Length < 3 || name.Length > 18) { rename.Text("Name Error", "Tên người chơi cần từ 3 đến 18 ký tự."); return; }
            RenameBusy(true);
            try
            {
                await AccountRuntime.Ensure().Account.UpdateProfileAsync(new UpdateProfileRequest { PlayerName = name });
                await PickleVerse.Progression.ProgressionRuntime.Instance.ReloadAsync();
                if (!this) return;
                CloseRename();
                Refresh();
                Notice("Đã lưu tên người chơi");
            }
            catch (Exception error) { if (this) rename.Text("Name Error", error is ApiException ? error.Message : "Chưa lưu được tên. Vui lòng thử lại."); }
            finally
            {
                if (this) RenameBusy(false);
            }
        }
    }
}
