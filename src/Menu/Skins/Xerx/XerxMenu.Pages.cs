using System;
using System.Collections.Generic;
using GorillaNetworking;
using NonsenseMenu.Mods.Core;
using UnityEngine;

namespace NonsenseMenu.Menu.Skins
{
    internal sealed partial class XerxMenu
    {
        // -----------------------------------------------------------------
        // Shared page state
        // -----------------------------------------------------------------
        private View _modBack = View.Tab;
        private Mod _mod;
        private string _query = string.Empty;
        private string _resultsFor;
        private readonly List<PageLine> _resultLines = new List<PageLine>();
        private readonly Dictionary<string, List<PageLine>> _lineCache = new Dictionary<string, List<PageLine>>();
        private string _liveSig = string.Empty;
        private readonly List<PageLine> _liveLines = new List<PageLine>();

        private void FinishKeys(bool save)
        {
            TextEdit edit = _edit;
            _edit = null;
            if (_pop == Pop.Keys) _pop = Pop.None;
            if (edit != null && save && !edit.Live) edit.Apply();
            _pokeDown = true;
            _dirty = true;
        }

        private void Use(float bottom)
        {
            _contentH = Mathf.Max(VH, bottom + 20f - VY);
        }

        // -----------------------------------------------------------------
        // Rail actions
        // -----------------------------------------------------------------
        private void LeaveRoom()
        {
            try
            {
                if (NetworkSystem.Instance != null && NetworkSystem.Instance.InRoom)
                {
                    NetworkSystem.Instance.ReturnToSinglePlayer();
                    Toast("Room", "Left the room");
                }
                else Toast("Room", "You are not in a room");
            }
            catch (Exception e) { Toast("Room", e.Message); }
            _pages = null;
            _dirty = true;
        }
    }
}
