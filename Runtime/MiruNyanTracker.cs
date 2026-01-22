using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using System;

namespace MiruNyan
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class MiruNyanTracker : UdonSharpBehaviour
    {
        [Header("Tracking Settings")]
        [Tooltip("Position change threshold in meters")]
        public float positionThreshold = 0.05f;

        [Tooltip("Body rotation change threshold in degrees")]
        public float rotationThreshold = 3f;

        [Tooltip("Head rotation change threshold in degrees")]
        public float headRotationThreshold = 5f;

        [Tooltip("Tracking interval in seconds")]
        [Range(0.1f, 2.0f)]
        public float trackingInterval = 0.5f;

        [Tooltip("Maximum players to track")]
        public int maxPlayers = 100;

        [Header("Privacy Settings")]
        [Tooltip("Include player display names in output")]
        public bool includeDisplayNames = true;

        [Header("Debug")]
        [Tooltip("Enable debug logging")]
        public bool debugMode = false;

        // Pre-allocated arrays for player state
        private VRCPlayerApi[] _players;
        private Vector3[] _lastPositions;
        private float[] _lastRotations;
        private Vector3[] _lastHeadPositions;
        private Vector3[] _lastHeadRotations;
        private bool[] _isTracked;
        private int[] _playerIds;

        // Tracking state
        private float _nextTrackTime;
        private bool _isInitialized;

        private void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            _players = new VRCPlayerApi[maxPlayers];
            _lastPositions = new Vector3[maxPlayers];
            _lastRotations = new float[maxPlayers];
            _lastHeadPositions = new Vector3[maxPlayers];
            _lastHeadRotations = new Vector3[maxPlayers];
            _isTracked = new bool[maxPlayers];
            _playerIds = new int[maxPlayers];

            for (int i = 0; i < maxPlayers; i++)
            {
                _lastPositions[i] = Vector3.zero;
                _lastRotations[i] = 0f;
                _lastHeadPositions[i] = Vector3.zero;
                _lastHeadRotations[i] = Vector3.zero;
                _isTracked[i] = false;
                _playerIds[i] = -1;
            }

            _isInitialized = true;

            if (debugMode)
            {
                Debug.Log("[MiruNyan] Initialized - v1.0");
            }
        }

        private void Update()
        {
            if (!_isInitialized) return;

            if (Time.time >= _nextTrackTime)
            {
                _nextTrackTime = Time.time + trackingInterval;
                TrackPlayers();
            }
        }

        private long GetTimestampMs()
        {
            return (DateTime.UtcNow.Ticks - 621355968000000000) / 10000;
        }

        private void TrackPlayers()
        {
            int playerCount = VRCPlayerApi.GetPlayerCount();
            if (playerCount == 0) return;

            VRCPlayerApi.GetPlayers(_players);

            long timestamp = GetTimestampMs();

            for (int i = 0; i < playerCount && i < maxPlayers; i++)
            {
                VRCPlayerApi player = _players[i];
                if (player == null || !player.IsValid()) continue;

                int playerId = player.playerId;
                int slot = FindOrAllocateSlot(playerId);
                if (slot < 0) continue;

                // Get player data
                Vector3 position = player.GetPosition();
                float bodyRotation = player.GetRotation().eulerAngles.y;

                // Get head tracking data
                VRCPlayerApi.TrackingData headData = player.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
                Vector3 headPosition = headData.position;
                Vector3 headRotation = headData.rotation.eulerAngles;

                // Check for changes
                bool positionChanged = Vector3.Distance(position, _lastPositions[slot]) > positionThreshold;
                bool bodyRotChanged = Mathf.Abs(Mathf.DeltaAngle(bodyRotation, _lastRotations[slot])) > rotationThreshold;
                bool headPosChanged = Vector3.Distance(headPosition, _lastHeadPositions[slot]) > positionThreshold;
                bool headRotChanged = Vector3.Angle(
                    Quaternion.Euler(_lastHeadRotations[slot]),
                    Quaternion.Euler(headRotation)
                ) > headRotationThreshold;

                bool hasChanged = !_isTracked[slot] || positionChanged || bodyRotChanged || headPosChanged || headRotChanged;

                if (hasChanged)
                {
                    // Update stored state
                    _lastPositions[slot] = position;
                    _lastRotations[slot] = bodyRotation;
                    _lastHeadPositions[slot] = headPosition;
                    _lastHeadRotations[slot] = headRotation;
                    _isTracked[slot] = true;

                    // Output this player's data
                    OutputPlayerData(player, timestamp, position, bodyRotation, headPosition, headRotation);
                }
            }

            CleanupStaleSlots(playerCount);
        }

        private int FindOrAllocateSlot(int playerId)
        {
            for (int i = 0; i < maxPlayers; i++)
            {
                if (_playerIds[i] == playerId)
                {
                    return i;
                }
            }

            for (int i = 0; i < maxPlayers; i++)
            {
                if (_playerIds[i] < 0)
                {
                    _playerIds[i] = playerId;
                    _isTracked[i] = false;
                    return i;
                }
            }

            return -1;
        }

        private void CleanupStaleSlots(int currentPlayerCount)
        {
            for (int i = 0; i < maxPlayers; i++)
            {
                if (_playerIds[i] < 0) continue;

                bool found = false;
                for (int j = 0; j < currentPlayerCount && j < maxPlayers; j++)
                {
                    if (_players[j] != null && _players[j].IsValid() && _players[j].playerId == _playerIds[i])
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    _playerIds[i] = -1;
                    _isTracked[i] = false;
                }
            }
        }

        private string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private void OutputPlayerData(VRCPlayerApi player, long timestamp, Vector3 pos, float bodyRot, Vector3 headPos, Vector3 headRot)
        {
            string displayName = includeDisplayNames ? EscapeJsonString(player.displayName) : "";
            bool isVR = player.IsUserInVR();
            bool isMaster = player.isMaster;
            int playerId = player.playerId;

            // Build readable JSON with nested body/head objects
            string json = "[MiruNyan]{";
            json += $"\"time\":{timestamp}";
            json += $",\"id\":{playerId}";

            if (includeDisplayNames)
            {
                json += $",\"name\":\"{displayName}\"";
            }

            // Body: position and rotation
            json += $",\"body\":{{\"position\":[{pos.x:F3},{pos.y:F3},{pos.z:F3}],\"rotation\":{bodyRot:F2}}}";

            // Head: position and rotation
            json += $",\"head\":{{\"position\":[{headPos.x:F3},{headPos.y:F3},{headPos.z:F3}],\"rotation\":[{headRot.x:F2},{headRot.y:F2},{headRot.z:F2}]}}";

            // Flags
            json += $",\"vr\":{(isVR ? "true" : "false")}";
            json += $",\"master\":{(isMaster ? "true" : "false")}";
            json += "}";

            Debug.Log(json);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            if (player == null) return;

            if (debugMode)
            {
                Debug.Log($"[MiruNyan] Player joined: {player.playerId} ({player.displayName})");
            }
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            if (player == null) return;

            int playerId = player.playerId;
            for (int i = 0; i < maxPlayers; i++)
            {
                if (_playerIds[i] == playerId)
                {
                    _playerIds[i] = -1;
                    _isTracked[i] = false;
                    break;
                }
            }

            if (debugMode)
            {
                Debug.Log($"[MiruNyan] Player left: {playerId}");
            }
        }
    }
}
