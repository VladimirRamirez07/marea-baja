using System.Collections.Generic;
using System.Linq;
using MareaBaja.Core;
using UnityEngine;
using UnityEngine.AI;

namespace MareaBaja.Gameplay
{
    /// <summary>
    /// What a neighbor decides between one stop of the routine and the next: talk with others, greet the player,
    /// look for a roof when it rains, run from a chase or just walk around a little.
    /// </summary>
    [RequireComponent(typeof(Customer), typeof(CharacterAnimator))]
    public sealed class StreetLife : MonoBehaviour
    {
        const float SecondsPerThought = 0.25f;
        const float AwakeDistance = 70f;
        const float ChatDistance = 2.4f;
        const float GreetDistance = 4.5f;
        const float ScareDistance = 13f;
        const float BumpDistance = 1.5f;
        const float FleeSeconds = 7f;
        const float RoofHeight = 6f;
        const float HeadRoom = 2.1f;

        static readonly List<StreetLife> Everyone = new List<StreetLife>();
        static readonly System.Random Dice = new System.Random();

        static readonly string[] Greetings = { "¡Teo!", "¿Qué hay, Teo?", "¡Buenas, Teo!", "¡Teo, mi gente!" };
        static readonly string[] Orders = { "¡Teo! ¿Y mi pedido?", "Teo, sigo esperando lo mío." };
        static readonly string[] Bumps = { "¡Cuidado, hombre!", "¡Ey, más despacio!", "¿Hay fuego o qué?" };
        static readonly string[] Scares = { "¡Yo no vi nada!", "¡Ay, la policía!", "¡Me voy, me voy!" };
        static readonly string[] Warnings = { "¡Corre, Teo!", "¡Por el callejón, Teo!" };
        static readonly string[] Hints = { "Guarda eso, que te ven.", "Teo, eso en la mano no." };
        static readonly string[] Doubts = { "¿Se le perdió algo?", "¿Y usted qué hace ahí agachado?" };

        sealed class Chat
        {
            public StreetLife First, Second;
            public string[] Lines;
            public int Next;
            public float NextAt;
        }

        Customer self;
        CharacterAnimator animator;
        LawSystem law;
        Chat chat;
        Transform attending;
        Vector3 shelter;
        float thinkAt, chatAt, greetAt, bumpAt, scareAt, strollAt, attendUntil, fleeUntil;
        bool isFleeing, hasShelter, isSheltered;
        int chaseSeen;

        public bool IsRunning => isFleeing;
        public bool IsChatting => chat != null;

        /// <summary>Stays in place for a moment, whatever the routine says.</summary>
        public bool IsStanding => chat != null || Time.time < attendUntil;

        /// <summary>Somebody to look at while standing.</summary>
        public Vector3? Facing => chat != null ? Partner.transform.position : Time.time < attendUntil && attending != null ? attending.position : (Vector3?)null;

        /// <summary>No need for an umbrella.</summary>
        public bool IsUnderRoof { get; private set; }

        StreetLife Partner => chat.First == this ? chat.Second : chat.First;
        TownDirectory Town => self.Town;

        void Awake()
        {
            self = GetComponent<Customer>();
            animator = GetComponent<CharacterAnimator>();
        }

        void Start()
        {
            law = Town.GetComponent<LawSystem>();
            thinkAt = Time.time + Random.value;
            chatAt = Time.time + Random.Range(6f, 40f);
            greetAt = Time.time + Random.Range(3f, 20f);
            strollAt = Time.time + Random.Range(8f, 30f);
        }

        void OnEnable() => Everyone.Add(this);

        void OnDisable()
        {
            EndChat();
            Everyone.Remove(this);
        }

        /// <summary>Forgets what it was doing, for example after the player sleeps.</summary>
        public void StartOver()
        {
            EndChat();
            attendUntil = 0f;
            isFleeing = false;
            LeaveShelter();
        }

        /// <summary>Stops and looks at somebody who comes to talk.</summary>
        public void Attend(Transform visitor, float seconds)
        {
            EndChat();
            attending = visitor;
            attendUntil = Time.time + seconds;
        }

        public void Think()
        {
            if (self.IsIndoors || self.IsTalking)
            {
                EndChat();
                return;
            }
            if (chat != null && chat.First == this) Continue();
            if (isFleeing && Time.time >= fleeUntil)
            {
                isFleeing = false;
                self.ReturnToRoutine();
            }
            if (Time.time < thinkAt) return;
            thinkAt = Time.time + SecondsPerThought;

            var toPlayer = Town.Player.position - transform.position;
            float distance = toPlayer.magnitude;
            if (distance > AwakeDistance) return;
            if (NoticeChase(distance) || isFleeing) return;
            LookForRoof();
            if (chat != null || Time.time < attendUntil) return;
            if (NoticePlayer(toPlayer, distance)) return;
            if (Time.time >= chatAt && LookForCompany()) return;
            if (Time.time >= strollAt) Stroll();
        }

        // The player and the police

        bool NoticeChase(float distance)
        {
            if (Time.time < scareAt) return false;
            bool isNear = distance < ScareDistance && law.Officers.Any(officer => officer.State == OfficerState.Chasing);
            if (!isNear) return false;
            scareAt = Time.time + 30f;
            EndChat();
            if (self.Relationship.IsKnown && self.Relationship.Trust >= Relationship.TrustToIntroduce)
            {
                Attend(Town.Player, 4f);
                animator.Say(Any(Warnings));
                return true;
            }
            animator.Say(Any(Scares));
            var away = transform.position - Town.Player.position;
            away.y = 0f;
            for (int i = 0; i < 5; i++)
            {
                var target = transform.position + Quaternion.Euler(0f, (i % 2 == 0 ? -1f : 1f) * 28f * i, 0f) * away.normalized * 13f;
                if (!NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas)) continue;
                isFleeing = true;
                fleeUntil = Time.time + FleeSeconds;
                LeaveShelter();
                self.Visit(hit.position);
                break;
            }
            return true;
        }

        bool NoticePlayer(Vector3 toPlayer, float distance)
        {
            if (distance > GreetDistance || law.IsBusy || law.HiddenIn != null || law.Player.Input.Modal != null) return false;
            var motor = law.Motor;
            if (distance < BumpDistance && motor.IsSprinting && Time.time >= bumpAt)
            {
                bumpAt = Time.time + 20f;
                Attend(Town.Player, 2f);
                animator.Say(Any(Bumps));
                return true;
            }
            toPlayer.y = 0f;
            if (Time.time < greetAt || Vector3.Angle(transform.forward, toPlayer) > 75f) return false;
            greetAt = Time.time + Random.Range(150f, 320f);
            bool known = self.Relationship.IsKnown;
            if (!known && !motor.IsCrouching) return false;
            Attend(Town.Player, 2.2f);
            if (!known) animator.Say(Any(Doubts));
            else if (law.IsIllegal(law.Player.Inventory.Hotbar.Held.Key)) animator.Say(Any(Hints));
            else
            {
                animator.Wave();
                animator.Say(Any(self.Order != null ? Orders : Greetings));
            }
            return true;
        }

        // Others

        bool LookForCompany()
        {
            chatAt = Time.time + Random.Range(5f, 12f);
            foreach (var other in Everyone)
            {
                if (other == this || !other.IsFree || IsInTheStreet || other.IsInTheStreet || (other.transform.position - transform.position).sqrMagnitude > ChatDistance * ChatDistance) continue;
                chat = other.chat = new Chat { First = this, Second = other, NextAt = Time.time + 0.7f, Lines = SmallTalk.Pick(Dice, Town.IsRaining, Town.Clock.Hour > 19f) };
                if (Random.value < 0.5f) animator.Wave();
                return true;
            }
            return false;
        }

        /// <summary>Nobody stops to talk in front of a car.</summary>
        bool IsInTheStreet => NavMesh.SamplePosition(transform.position, out var ground, 0.5f, NavMesh.AllAreas) && (ground.mask & ((1 << Streets.Road) | (1 << Streets.Crossing))) != 0;

        bool IsFree => chat == null && !isFleeing && !self.IsIndoors && !self.IsTalking && Time.time >= attendUntil && Time.time >= chatAt - 8f;

        void Continue()
        {
            if ((Partner.transform.position - transform.position).magnitude > ChatDistance * 1.6f)
            {
                EndChat();
                return;
            }
            if (Time.time < chat.NextAt) return;
            if (chat.Next >= chat.Lines.Length)
            {
                EndChat();
                return;
            }
            string line = chat.Lines[chat.Next];
            (chat.Next % 2 == 0 ? chat.First : chat.Second).animator.Say(line);
            chat.Next++;
            chat.NextAt = Time.time + CharacterAnimator.SecondsFor(line) + 0.5f;
        }

        void EndChat()
        {
            if (chat == null) return;
            var other = Partner;
            chat = null;
            other.chat = null;
            chatAt = Time.time + Random.Range(45f, 120f);
            other.chatAt = Time.time + Random.Range(45f, 120f);
        }

        // Rain and small walks

        void LookForRoof()
        {
            bool raining = Town.IsRaining;
            IsUnderRoof = raining && HasRoof(transform.position);
            if (!raining)
            {
                if (!isSheltered) return;
                LeaveShelter();
                self.ReturnToRoutine();
                return;
            }
            // Only whoever is standing around looks for a roof. The rest walk on with their umbrella.
            if (isSheltered || !self.IsAtPlace || IsUnderRoof) return;
            isSheltered = true;
            if (!FindRoof(out shelter)) return;
            hasShelter = true;
            self.Visit(shelter);
        }

        public void LeaveShelter()
        {
            isSheltered = false;
            hasShelter = false;
        }

        bool FindRoof(out Vector3 spot)
        {
            var path = new NavMeshPath();
            foreach (float radius in new[] { 3f, 5.5f, 8f, 11f })
            {
                float start = Random.Range(0f, 360f);
                for (int i = 0; i < 10; i++)
                {
                    var target = transform.position + Quaternion.Euler(0f, start + i * 36f, 0f) * Vector3.forward * radius;
                    if (!NavMesh.SamplePosition(target, out var hit, 1f, Streets.SafeMask) || !HasRoof(hit.position)) continue;
                    if (Everyone.Any(other => other.hasShelter && (other.shelter - hit.position).sqrMagnitude < 0.9f)) continue;
                    // Closed houses have a roof too, but there is no way in.
                    if (!NavMesh.CalculatePath(transform.position, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete || Length(path) > radius * 2.2f) continue;
                    spot = hit.position;
                    return true;
                }
            }
            spot = default;
            return false;
        }

        static bool HasRoof(Vector3 feet) => Physics.Raycast(feet + Vector3.up * HeadRoom, Vector3.up, RoofHeight, ~0, QueryTriggerInteraction.Ignore);

        static float Length(NavMeshPath path)
        {
            float total = 0f;
            for (int i = 1; i < path.corners.Length; i++) total += Vector3.Distance(path.corners[i - 1], path.corners[i]);
            return total;
        }

        /// <summary>Nobody stands like a statue for hours.</summary>
        void Stroll()
        {
            strollAt = Time.time + Random.Range(12f, 38f);
            if (!self.IsAtPlace || isSheltered) return;
            if (Random.value < 0.6f) self.ChangeSpot();
            else self.TurnABit(Random.Range(-70f, 70f));
        }

        static string Any(string[] lines) => lines[Random.Range(0, lines.Length)];
    }
}
