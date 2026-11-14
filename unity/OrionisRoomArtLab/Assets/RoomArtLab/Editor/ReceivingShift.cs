using System;
using System.Linq;
using UnityEngine;

namespace Orionis.RoomArtLab
{
    // Disposable lab traffic. Every worker owns one station while walking or working.
    public sealed class ReceivingShift
    {
        public const int WorkerCount = 6;
        private const float IdleSeconds = .65f;
        private readonly (Vector2 Position, float Facing)[] stations;
        private readonly int[] assignments = Enumerable.Range(0, WorkerCount).ToArray();
        private readonly float[] dwell = new float[WorkerCount];
        private int nextStation = WorkerCount;
        private int nextWorker;

        public ReceivingShift((Vector2 Position, float Facing)[] stations)
        {
            if (stations.Length != WorkerCount + 2) throw new ArgumentException("Receiving needs six staffed stations and two free stations.");
            this.stations = stations;
        }

        public (Vector2 Position, float Facing) StationFor(int worker) => stations[assignments[worker]];

        public bool Working(int worker) => dwell[worker] >= IdleSeconds && dwell[worker] < Finish(worker);

        private static float Finish(int worker) => IdleSeconds + 2.4f + worker * .18f;
        private static bool Travelling(DestinationActorMotion actor) =>
            actor.State == DestinationActorMotion.MotionState.Moving || actor.State == DestinationActorMotion.MotionState.Turning;

        public void Update(DestinationActorMotion[] actors, float seconds)
        {
            for (int worker = 0; worker < actors.Length; worker++)
                if (!Travelling(actors[worker])) dwell[worker] += seconds;

            int openTrips = 2 - actors.Count(Travelling);
            for (int offset = 0, first = nextWorker; offset < actors.Length && openTrips > 0; offset++) {
                int worker = (first + offset) % actors.Length;
                if (dwell[worker] < Finish(worker) || Travelling(actors[worker])) continue;
                while (assignments.Contains(nextStation)) nextStation = (nextStation + 1) % stations.Length;
                var destination = stations[nextStation];
                actors[worker].GoTo(destination.Position, destination.Facing);
                assignments[worker] = nextStation;
                nextStation = (nextStation + 1) % stations.Length;
                nextWorker = (worker + 1) % actors.Length;
                dwell[worker] = 0;
                openTrips--;
            }
        }
    }
}
