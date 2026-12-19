// Minimal test doubles. Movement, rendering and audio require the separate Unity walkthrough.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    public class MonoBehaviour {}
    public class Transform
    {
        public Vector3 position, localScale, forward;
        public GameObject gameObject = new();
        public Vector3 TransformPoint(Vector3 p) => p + position;
        public Vector3 InverseTransformPoint(Vector3 p) => p - position;
    }
    public static class Mathf
    {
        public const float PI = MathF.PI;
        public static float SmoothStep(float a,float b,float t) { t=Clamp01(t);return Lerp(a,b,t*t*(3-2*t)); }
        public static float Lerp(float a,float b,float t) => a + (b-a)*Clamp01(t);
        public static float Clamp(float x,float a,float b) => Math.Clamp(x,a,b);
        public static float Clamp01(float x) => Math.Clamp(x,0,1);
        public static float Min(float x,float y)=>Math.Min(x,y);
        public static float Sin(float a)=>MathF.Sin(a);
    }
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z) {this.x=x; this.y=y; this.z=z;}
        public static Vector3 up => new(0,1,0);
        public static Vector3 one => new(1,1,1);
        public float magnitude => MathF.Sqrt(x*x+y*y+z*z);
        public Vector3 normalized => magnitude == 0 ? default : this*(1f/magnitude);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float f)=>new(a.x*f,a.y*f,a.z*f);
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t)=>a+(b-a)*Mathf.Clamp01(t);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static Vector3 ProjectOnPlane(Vector3 v,Vector3 normal) => v-normal.normalized*Dot(v,normal.normalized); public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
    }
    public record struct Color(float r,float g,float b)
    {
        public static Color operator *(Color c,float f)=>new(c.r*f,c.g*f,c.b*f);
    }
    public class Rigidbody { public Vector3 position; public void MovePosition(Vector3 p) => position=p; }
    public class GameObject { public bool activeSelf; public void SetActive(bool on)=>activeSelf=on; }
    public class MaterialPropertyBlock
    {
        public Dictionary<string,float> values=new();
        public Color color;
        public void Clear() {values.Clear();color=default;}
        public void SetColor(string key,Color c) => color=c;
        public void SetFloat(string key,float s) => values[key]=s;
    }
    public class Material { public Color color = new(1,1,1); public bool HasProperty(string n)=>true; public Color GetColor(string n)=>color; }
    public class Renderer
    {
        public bool enabled;
        public class Box { public Vector3 center; }
        public Box bounds = new();
        public Material sharedMaterial = new();
        public Dictionary<string,float> values = new();
        public Color color;
        public void SetPropertyBlock(MaterialPropertyBlock block) {values=new(block.values);color=block.color;}
    }
    public class ParticleSystem
    {
        public Transform transform = new();
        public GameObject gameObject => transform.gameObject;
        public int emitted;
        public void Clear()=>emitted=0;
        public void Emit(int n)=>emitted+=n;
    }
    public class Light {public bool enabled; public float intensity; public Transform transform=new();}
    public class LineRenderer
    {
        public bool enabled;
        public Vector3[] points = new Vector3[25];
        public void SetPosition(int i,Vector3 p)=>points[i]=p;
    }
    public static class Time
    {
        public static float time;
        public const float deltaTime=.02f, fixedDeltaTime=.02f;
    }
}
namespace Underfoot
{
    public class UnderfootHomeGlow {public float Welcome;}
    public class UnderfootDemo
    {
        public Transform cave = new();
        public class Options {public bool Paused, ReducedEffects;}
        public class Player
        {
            public class Camera {public Transform transform = new();}
            public class Capsule {public float radius = .0144f;}
            public Camera orbit = new();
            public Transform transform = new();
            public float Height = .08f, CastPose;
            public Capsule Controller = new();
        }
        public class Sounds
        {
            public int launches, settles, songs, lastCue;
            public void Cast(int i) => launches++;
            public void Settle(int i) {settles++; lastCue=i;}
            public void Sing() => songs++;
        }
        public Options settings = new();
        public Player player = new();
        public Sounds soundscape = new();
        public bool InCave = true;
    }
}
