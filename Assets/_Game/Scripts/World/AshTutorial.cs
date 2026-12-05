using UnityEngine;

namespace ForgottenKhan
{
    public sealed class AshTutorial : MonoBehaviour
    {
        [SerializeField] private AssassinCombat combat;
        [SerializeField] private Transform trainingPost;
        [SerializeField] private Transform seal;
        [SerializeField] private Transform guard;
        private Vector3 guardHome;
        private GUIStyle speaker;
        private GUIStyle headline;
        private GUIStyle detail;
        private GUIStyle directionStyle;
        private GUIStyle distanceStyle;
        private Texture2D markerGlow;
        private Light waypointLight;
        private float styleScale;
        private AbyssTrial abyss;
        private Camera cameraView;
        private AssassinSurvival survival;
        private bool struckPost;
        private bool grabbedGoblin;
        private static readonly Color Panel = new(.039f, .064f, .063f, .94f);
        private readonly struct Lesson
        {
            public readonly string Title, Action, Destination;
            public readonly Vector3 Waypoint;
            public Lesson(string title, string action, string destination, Vector3 waypoint)
            {
                Title = title;
                Action = action;
                Destination = destination;
                Waypoint = waypoint;
            }
        }
        private float feedbackUntil;
        private string feedback;

        public void Configure(AssassinCombat playerCombat, Transform post, Transform gateSeal,
            Transform targetGuard)
        {
            combat = playerCombat;
            trainingPost = post;
            seal = gateSeal;
            guard = targetGuard;
        }

        public bool GoblinWalking { get; private set; }

        private void Update()
        {
            GoblinWalking = false;
            if (combat.IsPulling(guard)) grabbedGoblin = true;
            if (guard.GetComponent<GripFall>()?.enabled == true || guard.GetComponent<SlamLift>()?.Airborne == true || combat.Target.Health == 0 || !guardMotor.enabled || combat.DummyWindingUp || combat.DummySwinging
                || Cursor.lockState != CursorLockMode.Locked || combat.IsPulling(guard) || Time.timeScale <= 0f)
                return;
            AdvanceGoblin(combat.transform.position);
        }

        private void AdvanceGoblin(Vector3 player)
        {
            if (player.z < 24.7f || player.z > 32.5f || Mathf.Abs(player.y - guardHome.y) > .85f)
                return;

            Vector3 extent = (player - guardHome);
            if (extent.sqrMagnitude > 7.4f * 7.4f) return;
            Vector3 toward = Vector3.ProjectOnPlane(player - guard.position, Vector3.up);
            Vector3 start = guard.position + Vector3.up;
            Vector3 sight = combat.Aim.position - start;
            if (toward.sqrMagnitude < .0001f ||
                (Physics.Raycast(start, sight.normalized, out var wall, sight.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !wall.transform.IsChildOf(combat.transform)))
                return;

            guard.rotation = Quaternion.RotateTowards(guard.rotation,Quaternion.LookRotation(-toward.normalized),125f*Time.deltaTime);
            if (toward.sqrMagnitude <= 1.63f * 1.63f) return;
            Vector3 goal = new Vector3(Mathf.Clamp(player.x,-3.5f,4.6f), guard.position.y, Mathf.Clamp(player.z,25.45f,32.9f));
            Vector3 step = Vector3.ClampMagnitude(goal - guard.position, 1.10f * Time.deltaTime);
            Vector3 previous = guard.position;
            guardMotor.Move(step + Vector3.down * (2f * Time.deltaTime));
            GoblinWalking = Vector3.ProjectOnPlane(guard.position - previous, Vector3.up).sqrMagnitude > Mathf.Max(1e-9f, step.sqrMagnitude * .04f);
        }

        private CharacterController guardMotor;
        private Renderer[] guardArt;

        [SerializeField] private AshFoundryGate dungeonGate;
        public void ConfigureGate(AshFoundryGate gate) => dungeonGate = gate;

        private void Awake()
        {
            abyss = FindFirstObjectByType<AbyssTrial>();
            cameraView = combat.Aim.GetComponent<Camera>();
            survival = combat.GetComponent<AssassinSurvival>();
            guardHome = guard.position;
            guardMotor = guard.GetComponent<CharacterController>();
            guardArt = guard.GetComponentsInChildren<Renderer>();
            markerGlow = CreateMarkerGlow();
            waypointLight = new GameObject("Tutorial waypoint glow", typeof(Light)).GetComponent<Light>();
            waypointLight.transform.SetParent(transform, false);
            waypointLight.type = LightType.Point;
            waypointLight.color = new Color(.22f, 1f, .55f);
            waypointLight.range = 3f;
            waypointLight.shadows = LightShadows.None;
            waypointLight.enabled = false;
        }

        private void LateUpdate()
        {
            UpdateWaypointLight();
            bool alive = combat.Target.Health > 0;
            if (guardMotor.enabled == alive) return;
            guardMotor.enabled = alive;
            bool modelVisible = alive && guard.GetComponent<AshSpiritVisual>() == null;
            foreach (var renderer in guardArt)
                renderer.enabled = modelVisible;
        }

        public void RestoreGuard()
        {
            guardMotor.enabled = false;
            guard.position = guardHome;
            guardMotor.enabled = true;
            if (guard.GetComponent<AshSpiritVisual>() == null)
                foreach (var renderer in guardArt) renderer.enabled = true;
        }

        public bool TryStrike(Ray ray, float reach, bool heavy, out string message)
        {
            message = "";
            if (!Physics.Raycast(ray, out var hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            if (hit.transform.IsChildOf(trainingPost))
            {
                struckPost = true;
                message = "Попал. Теперь разбей печать.";
            }
            else if (seal.gameObject.activeSelf && hit.transform.IsChildOf(seal))
            {
                if (heavy)
                {
                    seal.gameObject.SetActive(false);
                    message = "Печать разбита";
                }
                else
                    message = "Печать · Shift + ЛКМ";
            }
            else
                return false;

            feedback = message;
            feedbackUntil = Time.time + 1.15f;
            return true;
        }

        private Lesson CurrentLesson(Vector3 player)
        {
            if (combat.Dungeon && combat.Dungeon.Inside)
            {
                int remaining = combat.Dungeon.Remaining;
                if (remaining == 0)
                    return new Lesson("Выйди из подземелья", "", "Выход за лавкой", combat.Dungeon.MerchantPoint + new Vector3(2.3f, 1.1f, 2.5f));
                return new Lesson($"Зачисти подземелье · осталось {remaining}", "", "Ближайший гоблин", combat.Dungeon.NextEnemyPoint(player));
            }

            if(combat.Matrix && combat.Matrix.InDimension)
                return new Lesson("Восстанови цепь", "Удерживай E и переноси блоки к разъёмам.", "Терминал", combat.Matrix.ObjectivePoint);
            if(combat.Matrix && combat.Matrix.InArena)
                return combat.Matrix.Defeated
                    ? combat.Matrix.DecryptionComplete
                        ? new Lesson("Войди в портал", "Матрица отключена. Продолжай путь к Красному дракону.", "Портал", combat.Matrix.ObjectivePoint)
                        : new Lesson("Дешифровка способности Хранителя Матрицы", "Дождись завершения дешифровки.", "Эссенция", combat.Matrix.ObjectivePoint)
                    : new Lesson("Одолей Хранителя матрицы", "Бей молотом. Отрази импульс ПКМ для полного урона.", "Ядро матрицы", combat.Matrix.ObjectivePoint);
            if(combat.Matrix && combat.Matrix.Approaching)
                return new Lesson("Исследуй сигнал", "Подойди к двери.", "Врата матрицы", combat.Matrix.ObjectivePoint);
            if (combat.Prison && player.x >= 79f)
                return combat.Prison.Defeated
                    ? new Lesson("Красный дракон повержен", "", "", Vector3.zero)
                    : new Lesson("Одолей красного дракона", "", "Лунная арена", combat.Prison.ObjectivePoint);
            if (abyss && abyss.TryGetObjective(player, out string abyssTitle, out _, out Vector3 abyssPoint))
                return new Lesson(abyssTitle, "", abyss.Completed ? "" : "Следующий участок", abyssPoint);

            float z = player.z;
            if (z < 4.15f)
                return new Lesson("Выйди из склепа", "WASD — иди, мышь — осмотрись.", "Двор за первой аркой", new Vector3(0, 1.2f, 6.2f));
            if (z < 14.5f && seal.gameObject.activeSelf)
            {
                if (!struckPost && z < 10.75f)
                    return new Lesson("Попробуй молот", "Подойди к колоде и ударь ЛКМ.", "Учебная колода слева", trainingPost.position + Vector3.up * 1.2f);
                return new Lesson("Разбей печать", "Подойди к печати и нажми Shift + ЛКМ.", "Зелёная печать впереди", seal.position + Vector3.up * 1.25f);
            }

            if (z < 17.6f && player.x < 4f)
                return new Lesson("Подойди к разлому", "Пройди через открывшуюся арку.", "Латунная кромка впереди", new Vector3(0, 1f, 18.15f));
            if ((z < 24.45f && (z < 21.85f || player.y < -.34f)) || (z < 27.1f && player.x >= 4.55f))
            {
                if ((player.y < -.34f && player.x < 5f) || player.x >= 4.55f)
                {
                    if (player.x < 5f)
                        return new Lesson("Поднимись по лестнице", "Поверни направо и поднимись по ступеням.", "Лестница на нижней полке", new Vector3(3.6f, .05f, 22.8f));
                    Vector3 bend = z < 19.65f ? new Vector3(8.43f, .07f, 19.78f)
                        : z < 22.05f ? new Vector3(8.74f, .23f, 22.24f)
                        : z < 24.45f ? new Vector3(7.15f, .55f, 24.60f) : new Vector3(3.8f, .85f, 26.90f);
                    return new Lesson("Обойди разлом", "Следуй по внешней каменной тропе.", "Подъём к площадке захвата", bend);
                }

                return new Lesson("Пересеки разлом", "У края нажми Q вперёд. Справа есть нижний обход.", "Противоположный край", new Vector3(0, .95f, 22.25f));
            }

            if (z < 33.65f)
            {
                if (combat.Target.Health > 0)
                    return grabbedGoblin
                        ? new Lesson("Ударь гоблина", "ЛКМ — удар. Q и ЛКМ в рывке — удар в движении.", "Гоблин с дубиной", guard.position + Vector3.up * 1.10f)
                        : new Lesson("Подтяни гоблина", "Наведи прицел на гоблина и нажми E.", "Гоблин на площадке", guard.position + Vector3.up * 1.12f);
                if(combat.Dungeon && !combat.Dungeon.Completed)
                    return new Lesson("Заработай монеты", "Убивай гоблинов и подбирай монеты. Торговец у выхода поможет перед боем с магом.", "Вход в подземелье", new Vector3(0,1.1f,33.1f));
                return new Lesson("Иди к магу", "Пройди справа от первого столба.", "Вход во двор мага", new Vector3(1.65f,1.10f,35.65f));
            }

            if (dungeonGate != null && !dungeonGate.IsOpening && dungeonGate.OnReadingPad(player))
                return new Lesson("Дешифровка печати", "", "", Vector3.zero);

            if (z < 46.85f && combat.TutorialMagician && !combat.TutorialMagician.Defeated)
            {
                if(combat.Target.Health>0)
                    return new Lesson("Одолей гоблина", "Вернись к гоблину, чтобы вызвать мага.", "Гоблин с дубиной", guard.position+Vector3.up);
                return new Lesson("Отрази фаерболы", "Смотри на летящий шар и держи ПКМ. Верни магу один фаербол.", "Dark Magician", combat.TutorialMagician.transform.position+Vector3.up*1.27f);
            }

            if (z < 46.85f && combat.Archer != null && combat.Archer.Health > 0)
            {
                if (player.x >= 5.9f)
                    return new Lesson("Зайди с фланга", "Иди по внешней террасе к выходу из двора.", "Обход справа", new Vector3(z < 40f ? 9.15f : 6.15f, .90f, z < 40f ? 41.25f : 46.4f));
                return new Lesson("Закройся щитом", "Держи ПКМ лицом к стрелку. Пройди между укрытиями.", "Столбы ведут к воротам", combat.Archer.transform.position + Vector3.up * 1.27f);
            }

            if (z < 51.25f && dungeonGate != null && !dungeonGate.IsOpening)
                return new Lesson("Дешифровка печати", "Встань в светящийся круг по центру перед воротами.",
                    "Точка обзора замка", dungeonGate.ReadingPoint + Vector3.up * .1f);
            if (z < 61f)
                return new Lesson("Войди в Литейную", "Дождись открытия створок и спустись по лестнице.", "Лестница под скалой", new Vector3(0, z < 51.3f ? 1.55f : z < 55f ? -.28f : -1.65f, z < 51.3f ? 50.8f : z < 55f ? 55.5f : 61.2f));
            if (z >= 68f && combat.Foundry)
            {
                if (!combat.Foundry.Won)
                    return new Lesson("Одолей Хранителя душ", "", "Зал Хранителя", combat.Foundry.ObjectivePoint);
                if (!combat.Foundry.SummonUnlocked)
                    return new Lesson("Дешифровка способности Хранителя душ", "Подойди к эссенции и нажми V после дешифровки.", "Эссенция Хранителя", combat.Foundry.ObjectivePoint);
                return new Lesson("Спустись в Бездну", "", "Выход из Литейной", new Vector3(0,-1.4f,107f));
            }
            return new Lesson("Пепельный порог пройден", "Пройди через вестибюль в зал Хранителя душ.", "", Vector3.zero);
        }

        private void UpdateWaypointLight()
        {
            if (Cursor.lockState != CursorLockMode.Locked || survival.ResolvingDeath)
            {
                waypointLight.enabled = false;
                return;
            }

            Lesson lesson = CurrentLesson(combat.transform.position);
            waypointLight.enabled = lesson.Destination.Length > 0;
            if (!waypointLight.enabled) return;
            waypointLight.transform.position = lesson.Waypoint + Vector3.up * .18f;
            waypointLight.intensity = 2.05f + Mathf.Sin(Time.unscaledTime * 3.3f) * .37f;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !combat || Cursor.lockState != CursorLockMode.Locked
                || survival.ResolvingDeath || GameJamPolish.For(combat)?.Opening==true || GameJamPolish.For(combat)?.ChoosingReward==true)
                return;

            Lesson lesson = CurrentLesson(combat.transform.position);
            float scale = AshHudStyle.Scale;
            UpdateGuideStyles(scale);
            float width = Mathf.Min(376f * scale, Screen.width * .47f);
            float pad = 15f * scale;
            float textWidth = width - 2 * pad;
            float right = Screen.width - 16f * scale;
            bool hasMarker = lesson.Destination.Length > 0 && lesson.Waypoint != Vector3.zero;
            float distance = hasMarker ? Vector3.Distance(combat.transform.position, lesson.Waypoint) : 0f;
            string destination = hasMarker
                ? $"{Bearing(lesson.Waypoint)}  {lesson.Destination}  ·  {Mathf.CeilToInt(distance)} м"
                : lesson.Destination;

            float titleHeight = headline.CalcHeight(new GUIContent(lesson.Title), textWidth);
            float destinationHeight = destination.Length > 0
                ? directionStyle.CalcHeight(new GUIContent(destination), textWidth) + 4f * scale : 0f;
            var quest = new Rect(right - width, 13f * scale, width, 41f * scale + titleHeight + destinationHeight);
            AshHudStyle.Panel(quest, scale);
            GUI.Label(new Rect(quest.x + pad, quest.y + 8f * scale, textWidth, 22f * scale), "КВЕСТЫ", speaker);
            GUI.Label(new Rect(quest.x + pad, quest.y + 30f * scale, textWidth, titleHeight), lesson.Title, headline);
            if (destinationHeight > 0)
                GUI.Label(new Rect(quest.x + pad, quest.y + 30f * scale + titleHeight, textWidth, destinationHeight), destination, directionStyle);

            Rect occupied = quest;
            if (lesson.Action.Length > 0)
            {
                string message = Time.time < feedbackUntil ? feedback : lesson.Action;
                float portraitWidth = 72f * scale;
                float bodyWidth = textWidth - portraitWidth;
                float bodyHeight = detail.CalcHeight(new GUIContent(message), bodyWidth);
                var hint = new Rect(quest.x, quest.yMax + 8f * scale, width,
                    Mathf.Max(83f * scale, 42f * scale + bodyHeight));
                AshHudStyle.Panel(hint, scale);
                AshHudStyle.Portrait(new Rect(hint.x + 4f * scale, hint.y + 6f * scale, portraitWidth, hint.height - 12f * scale));
                float textLeft = hint.x + pad + portraitWidth;
                GUI.Label(new Rect(textLeft, hint.y + 8f * scale, bodyWidth, 23f * scale), "АРХИТЕКТОР", speaker);
                GUI.Label(new Rect(textLeft, hint.y + 30f * scale, bodyWidth, bodyHeight), message, detail);
                occupied.yMax = hint.yMax;
            }

            if (hasMarker) DrawMarker(lesson.Waypoint, distance, scale, occupied);
        }

        private void UpdateGuideStyles(float scale)
        {
            if (headline != null && Mathf.Abs(styleScale - scale) < .005f) return;
            styleScale = scale;
            speaker = TextStyle(15f, AshHudStyle.Gold, FontStyle.Bold);
            headline = TextStyle(21f, AshHudStyle.Text, FontStyle.Bold);
            detail = TextStyle(19f, AshHudStyle.Text, FontStyle.Normal);
            directionStyle = TextStyle(16f, AshHudStyle.Accent, FontStyle.Bold);
            distanceStyle = TextStyle(17f, new Color(.81f, 1f, .88f), FontStyle.Bold);
            distanceStyle.alignment = TextAnchor.MiddleCenter;

            GUIStyle TextStyle(float size, Color color, FontStyle font) => new(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(size * scale),
                fontStyle = font,
                wordWrap = true,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = color }
            };
        }

        private string Bearing(Vector3 waypoint)
        {
            Vector3 local = combat.transform.InverseTransformPoint(waypoint);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(angle) > 145f) return "↓";
            if (angle > 28f) return "→";
            if (angle < -28f) return "←";
            return "↑";
        }

        private void DrawMarker(Vector3 waypoint, float distance, float scale, Rect panel)
        {
            Vector3 cameraPoint = cameraView.WorldToViewportPoint(waypoint);
            Vector3 relative = combat.transform.InverseTransformPoint(waypoint);
            Rect safe = new(66f * scale, 59f * scale,Screen.width - 132f * scale, Screen.height - 134f * scale);
            if (safe.width < 1f || safe.height < 1f) return;

            Vector2 point = LocateMarker(cameraPoint, relative, safe, Screen.width, Screen.height, out bool edge);
            if (point.x > panel.xMin-20f*scale && point.y < panel.yMax+29f*scale)
                point.y = Mathf.Min(safe.yMax, panel.yMax+29f*scale);
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 4.6f);
            float diameter = (69f + 19f * pulse) * scale;
            Color previousColor = GUI.color;
            GUI.color = new Color(.21f, .99f, .56f, .56f + pulse * .24f);
            GUI.DrawTexture(new Rect(point.x - diameter / 2, point.y - diameter / 2, diameter, diameter), markerGlow);
            GUI.color = previousColor;
            Diamond(point.x, point.y, (13f + pulse * 1.6f) * scale, new Color(.64f, 1f, .75f), new Color(.055f, .26f, .15f));
            if (edge)
            {
                Vector2 arrow = (point - safe.center).normalized;
                float rotation = Mathf.Atan2(arrow.y, arrow.x) * Mathf.Rad2Deg + 90f;
                Matrix4x4 previousMatrix = GUI.matrix;
                var arrowCenter = point + arrow * 20f * scale;
                GUIUtility.RotateAroundPivot(rotation, arrowCenter);
                Fill(new Rect(arrowCenter.x - 1.5f * scale, arrowCenter.y - 9f * scale, 3f * scale, 12f * scale), Color.white);
                GUI.matrix = previousMatrix;
            }
            else
            {
                var label = new Rect(point.x - 35f * scale, point.y + 20f * scale, 70f * scale, 24f * scale);
                Fill(label, Panel);
                GUI.Label(label, $"{Mathf.CeilToInt(distance)} м", distanceStyle);
            }
        }

        private static Vector2 LocateMarker(Vector3 projected, Vector3 relative, Rect safe, float width, float height, out bool edge)
        {
            Vector2 screen = new(projected.x * width, (1f - projected.y) * height);
            edge = projected.z <= .1f || !safe.Contains(screen);
            if (!edge) return screen;

            Vector2 toward = projected.z > .1f ? screen - safe.center : new Vector2(relative.x, Mathf.Max(.12f, -relative.z));
            if (toward.sqrMagnitude < .001f) toward = Vector2.down;
            float distance = Mathf.Min(safe.width * .5f / Mathf.Max(.001f, Mathf.Abs(toward.x)),
                safe.height * .5f / Mathf.Max(.001f, Mathf.Abs(toward.y)));
            return safe.center + distance * toward;
        }

        private static void Diamond(float x, float y, float size, Color edge, Color core)
        {
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
            Fill(new Rect(x - size * .5f, y - size * .5f, size, size), edge);
            Fill(new Rect(x - size * .28f, y - size * .28f, size * .56f, size * .56f), core);
            GUI.matrix = previous;
        }

        private static Texture2D CreateMarkerGlow()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Tutorial marker halo", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 center = new((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f);
                float intensity = Mathf.Pow(Mathf.Clamp01(1f - center.magnitude), 2.6f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(intensity * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (markerGlow != null) Destroy(markerGlow);
        }

        private static void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
