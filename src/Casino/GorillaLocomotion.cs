// The movement below is a port of Player.cs from GorillaLocomotion, the locomotion system used in Gorilla Tag.
// The hand logic, collision checks and tuning values are the original ones. Its Rigidbody and Transforms are replaced by callbacks, because the
// player rig here belongs to Beat Saber.
//
// MIT License
//
// Copyright (c) 2021 Another-Axiom
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.
using System;
using UnityEngine;

namespace BeatGamesCasino
{
    public class GorillaLocomotion
    {
        public delegate bool SphereTest(Vector3 from, float radius, Vector3 direction, float distance, out RaycastHit hit);
        public delegate bool RayTest(Vector3 from, Vector3 direction, float distance, out RaycastHit hit);

        // the values of the original Gorilla Rig prefab
        const int velocityHistorySize = 8;
        const float unStickDistance = 1f, velocityLimit = .4f, minimumRaycastDistance = .05f, defaultSlideFactor = .03f, defaultPrecision = .995f;
        public float MaxArm = 1.5f /* longer only with a saber in the hand */, MaxJumpSpeed = 6.5f, JumpMultiplier = 1.1f;

        readonly Func<Vector3> head; readonly Func<int, Vector3?> controller; readonly Func<Vector3, Vector3> moveBody; readonly SphereTest sphereCast; readonly RayTest raycast;
        readonly Vector3[] lastHandPosition = new Vector3[2], velocityHistory = new Vector3[velocityHistorySize], firstIteration = new Vector3[2]; readonly bool[] colliding = new bool[2], here = new bool[2];
        int velocityIndex; Vector3 denormalizedVelocityAverage, contact;

        /// <summary>What the original keeps in its rigidbody.</summary>
        public Vector3 Velocity;
        public readonly bool[] Touching = new bool[2];
        /// <summary>Which way the surface under each hand faces.</summary>
        public readonly Vector3[] Normal = new Vector3[2];

        /// <summary>moveBody moves the player as far as the room allows and returns how far that was.</summary>
        public GorillaLocomotion(Func<Vector3> head, Func<int, Vector3?> controller, Func<Vector3, Vector3> moveBody, SphereTest sphereCast, RayTest raycast)
        {
            this.head = head; this.controller = controller; this.moveBody = moveBody; this.sphereCast = sphereCast; this.raycast = raycast;
        }

        public void InitializeValues()
        {
            Velocity = denormalizedVelocityAverage = Vector3.zero; velocityIndex = 0; Array.Clear(velocityHistory, 0, velocityHistorySize); LetGo(); for (int i = 0; i < 2; i++) if (here[i]) Surface(i);
        }
        /// <summary>Both hands let go of what they hold.</summary>
        public void LetGo() { for (int i = 0; i < 2; i++) { Touching[i] = false; here[i] = controller(i).HasValue; if (here[i]) lastHandPosition[i] = CurrentHandPosition(i); } }

        // not in the original: here people arrive by teleport, and their hands may arrive inside the ground, where they touch nothing and can't push
        /// <summary>How low the ground of this place is. No hand belongs below it.</summary>
        public float Base = float.NegativeInfinity; float quiet; readonly float[] under = new float[2];
        /// <summary>If something solid is between the head and a hand, the hand is put on the near side of it. The push that gives is no jump, so its speed is forgotten.</summary>
        void Surface(int i)
        {
            Vector3 h = head(), way = CurrentHandPosition(i) - h; RaycastHit hit; under[i] = 0; if (way.magnitude < 1e-3f || !sphereCast(h, minimumRaycastDistance * defaultPrecision, way, way.magnitude, out hit)) return; lastHandPosition[i] = h + way.normalized * Mathf.Max(0, hit.distance - .002f); quiet = .15f;
        }

        public Vector3 HandPosition(int i) { return lastHandPosition[i]; }

        Vector3 CurrentHandPosition(int i)
        {
            Vector3 h = head(), p = controller(i) ?? lastHandPosition[i]; return (p - h).magnitude < MaxArm ? p : h + (p - h).normalized * MaxArm;
        }

        /// <summary>One frame. flown is how far the body already moved through the air in this frame.</summary>
        public void Update(float deltaTime, Vector3 flown)
        {
            Vector3 finalPosition; RaycastHit hitInfo; for (int i = 0; i < 2; i++) { if (Touching[i] || !here[i] || lastHandPosition[i].y > Base - .06f) under[i] = 0; else if ((under[i] += deltaTime) > .1f) Surface(i); }
            for (int i = 0; i < 2; i++)
            {
                colliding[i] = false; firstIteration[i] = Vector3.zero; bool now = controller(i).HasValue; if (now && !here[i]) { lastHandPosition[i] = CurrentHandPosition(i); Touching[i] = false; } here[i] = now; if (!now) { Touching[i] = false; continue; }
                Vector3 distanceTraveled = CurrentHandPosition(i) - lastHandPosition[i] + Vector3.down * 2f * 9.8f * deltaTime * deltaTime;
                if (IterativeCollisionSphereCast(lastHandPosition[i], minimumRaycastDistance, distanceTraveled, defaultPrecision, out finalPosition, true))
                {
                    //this lets you stick to the position you touch, as long as you keep touching the surface this will be the zero point for that hand
                    firstIteration[i] = (Touching[i] ? lastHandPosition[i] : finalPosition) - CurrentHandPosition(i); Velocity = Vector3.zero; colliding[i] = true; Normal[i] = contact;
                }
            }

            //average or add. averaging lets you grab stuff with both hands at the same time
            Vector3 rigidBodyMovement = firstIteration[0] + firstIteration[1]; if (Both) rigidBodyMovement /= 2;

            //the head check of the original is part of moveBody, which keeps the head and the body out of everything
            if (rigidBodyMovement != Vector3.zero) flown += moveBody(rigidBodyMovement);

            for (int i = 0; i < 2; i++)
            {   //do final hand position
                if (!here[i]) continue; Vector3 distanceTraveled = CurrentHandPosition(i) - lastHandPosition[i];
                if (IterativeCollisionSphereCast(lastHandPosition[i], minimumRaycastDistance, distanceTraveled, defaultPrecision, out finalPosition, !Both)) { lastHandPosition[i] = finalPosition; colliding[i] = true; Normal[i] = contact; }
                else lastHandPosition[i] = CurrentHandPosition(i);
            }

            StoreVelocities(flown / deltaTime);

            if ((colliding[0] || colliding[1]) && denormalizedVelocityAverage.magnitude > velocityLimit)
                Velocity = denormalizedVelocityAverage.magnitude * JumpMultiplier > MaxJumpSpeed ? denormalizedVelocityAverage.normalized * MaxJumpSpeed : JumpMultiplier * denormalizedVelocityAverage;

            if (quiet > 0) { quiet -= deltaTime; Velocity = denormalizedVelocityAverage = Vector3.zero; Array.Clear(velocityHistory, 0, velocityHistorySize); }

            for (int i = 0; i < 2; i++)
            {   //check to see if a hand is stuck and we should unstick it
                if (!colliding[i]) continue; Vector3 now = CurrentHandPosition(i), h = head();
                if ((now - lastHandPosition[i]).magnitude > unStickDistance && !sphereCast(h, minimumRaycastDistance * defaultPrecision, now - h, (now - h).magnitude - minimumRaycastDistance, out hitInfo)) { lastHandPosition[i] = now; colliding[i] = false; }
            }
            for (int i = 0; i < 2; i++) Touching[i] = colliding[i];
        }
        bool Both { get { return (colliding[0] || Touching[0]) && (colliding[1] || Touching[1]); } }

        bool IterativeCollisionSphereCast(Vector3 startPosition, float sphereRadius, Vector3 movementVector, float precision, out Vector3 endPosition, bool singleHand)
        {
            RaycastHit hitInfo;
            //first spherecast from the starting position to the final position
            if (CollisionsSphereCast(startPosition, sphereRadius * precision, movementVector, precision, out endPosition, out hitInfo))
            {
                //if we hit a surface, do a bit of a slide. this makes it so if you grab with two hands you don't stick 100%, and if you're pushing along a surface while braced with your head, your hand will slide a bit
                contact = hitInfo.normal;
                //take the surface normal that we hit, then along that plane, do a spherecast to a position a small distance away to account for moving perpendicular to that surface
                Vector3 firstPosition = endPosition; float slipPercentage = !singleHand ? defaultSlideFactor : 0.001f;
                Vector3 movementToProjectedAboveCollisionPlane = Vector3.ProjectOnPlane(startPosition + movementVector - firstPosition, hitInfo.normal) * slipPercentage;
                //if we hit trying to move perpendicularly, stop there and our end position is the final spot we hit
                if (CollisionsSphereCast(endPosition, sphereRadius, movementToProjectedAboveCollisionPlane, precision * precision, out endPosition, out hitInfo)) return true;
                //if not, try to move closer towards the true point to account for the fact that the movement along the normal of the hit could have moved you away from the surface
                if (CollisionsSphereCast(movementToProjectedAboveCollisionPlane + firstPosition, sphereRadius, startPosition + movementVector - (movementToProjectedAboveCollisionPlane + firstPosition), precision * precision * precision, out endPosition, out hitInfo)) return true;
                //the sliding motion got you around some corner or something and let you get to your final point. back off because something strange happened, so just don't do the slide
                endPosition = firstPosition; return true;
            }
            //as kind of a sanity check, try a smaller spherecast. this accounts for times when the original spherecast was already touching a surface so it didn't trigger correctly
            if (CollisionsSphereCast(startPosition, sphereRadius * precision * 0.66f, movementVector.normalized * (movementVector.magnitude + sphereRadius * precision * 0.34f), precision * 0.66f, out endPosition, out hitInfo)) { contact = hitInfo.normal; endPosition = startPosition; return true; }
            endPosition = Vector3.zero; return false;
        }

        bool CollisionsSphereCast(Vector3 startPosition, float sphereRadius, Vector3 movementVector, float precision, out Vector3 finalPosition, out RaycastHit hitInfo)
        {
            //kind of like a souped up spherecast. includes checks to make sure that the sphere we're using, if it touches a surface, is pushed away the correct distance (the original sphereradius distance). since you might
            //be pushing into sharp corners, this might not always be valid, so that's what the extra checks are for
            RaycastHit innerHit;
            if (sphereCast(startPosition, sphereRadius * precision, movementVector, movementVector.magnitude + sphereRadius * (1 - precision), out hitInfo))
            {
                //if we hit, we're trying to move to a position a sphereradius distance from the normal
                finalPosition = hitInfo.point + hitInfo.normal * sphereRadius; Vector3 way = finalPosition - startPosition;
                //check a spherecast from the original position to the intended final position
                if (sphereCast(startPosition, sphereRadius * precision * precision, way, way.magnitude + sphereRadius * (1 - precision * precision), out innerHit))
                {
                    finalPosition = startPosition + way.normalized * Mathf.Max(0, hitInfo.distance - sphereRadius * (1f - precision * precision)); hitInfo = innerHit;
                }
                //bonus raycast check to make sure that something odd didn't happen with the spherecast. helps prevent clipping through geometry
                else if (raycast(startPosition, way, way.magnitude + sphereRadius * precision * precision * 0.999f, out innerHit)) { finalPosition = startPosition; hitInfo = innerHit; }
                return true;
            }
            //anti-clipping through geometry check
            if (raycast(startPosition, movementVector, movementVector.magnitude + sphereRadius * precision * 0.999f, out hitInfo)) { finalPosition = startPosition; return true; }
            finalPosition = Vector3.zero; return false;
        }

        public void Turn(float degrees)
        {
            var q = Quaternion.Euler(0, degrees, 0); denormalizedVelocityAverage = q * denormalizedVelocityAverage; for (int i = 0; i < velocityHistory.Length; i++) velocityHistory[i] = q * velocityHistory[i];
        }

        void StoreVelocities(Vector3 currentVelocity)
        {
            velocityIndex = (velocityIndex + 1) % velocityHistorySize; Vector3 oldestVelocity = velocityHistory[velocityIndex]; denormalizedVelocityAverage += (currentVelocity - oldestVelocity) / velocityHistorySize; velocityHistory[velocityIndex] = currentVelocity;
        }
    }
}
