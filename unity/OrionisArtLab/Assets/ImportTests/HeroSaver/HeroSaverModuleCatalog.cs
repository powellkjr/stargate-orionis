using System;
using UnityEngine;
namespace Orionis.ImportTests
{
 [Serializable] public sealed class HeroSaverModulePart
 {
  public string name,socket;
  public GameObject model;
  public Material material;
  public HeroSaverCapturedGrip grip;
  public string attachmentBone,sourceModel;
  public Matrix4x4 placement=Matrix4x4.identity;
  public bool helper;
 }
 [Serializable] public sealed class HeroSaverModuleOption
 {
  public string slot,label,capture;
  public bool head;
  public HeroSaverModulePart[] parts;
  public Mesh bodyMask;
 }
 [Serializable] public sealed class HeroSaverModuleOutfit
 {
  public string label;
  public int[] options;
  public GameObject assembledReference;
 }
 public sealed class HeroSaverModuleCatalog : ScriptableObject
 {
  public HeroSaverModuleOption[] options;
  public HeroSaverModuleOutfit[] outfits;
  public Matrix4x4[] headFits;
  public int[] duplicateOf;
 }
}
