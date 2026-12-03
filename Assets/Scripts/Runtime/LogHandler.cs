/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Nils Duval (MotionSpell)
 * Copyright: (C) 2025 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class LogHandler : MonoBehaviour
{
        private uint maxLogMessages = 15;
        private Queue logQueue = new Queue();
        public bool showLog = false;

        void HandleLog(string logString, string stackTrace, LogType type)
        {
            logQueue.Enqueue("[" + type + "] : " + logString);
            if (type == LogType.Exception)
                logQueue.Enqueue(stackTrace);
            while (logQueue.Count > maxLogMessages)
                logQueue.Dequeue();
        }

        void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        void Update(){
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.lKey.wasPressedThisFrame)
            {
                if(showLog){
                    showLog = false;
                } else {
                    showLog = true;
                }
            }
        }

        void OnGUI()
        {
            if (showLog)
            {
                int offset = 100;
                GUILayout.BeginArea(new Rect(0, offset, Screen.width, Screen.height-2*offset));
                GUILayout.BeginVertical();
                GUILayout.FlexibleSpace();
                GUILayout.Label("\n" + string.Join("\n", logQueue.ToArray()));
                GUILayout.EndVertical();
                GUILayout.EndArea();
            }
        }

}
