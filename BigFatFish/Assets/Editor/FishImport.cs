using System.Linq;
using UnityEditor;
using UnityEngine;

class FishImport : AssetPostprocessor
{
    public const string Source = "Assets/Private/Fish.fbx";
    void OnPreprocessModel()
    {
        if (assetPath != Source) return;
        var m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Generic;
        m.importBlendShapes = true;
        m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        m.materialLocation = ModelImporterMaterialLocation.InPrefab;
        m.animationCompression = ModelImporterAnimationCompression.Off;
        m.importCameras = m.importLights = false;
        m.importAnimation = true;
        m.optimizeGameObjects = false;
        m.isReadable = false;
    }
    void OnPostprocessModel(GameObject root)
    {
        if(assetPath!=Source)return;
        var face=root.GetComponentsInChildren<SkinnedMeshRenderer>().FirstOrDefault(x=>x.sharedMesh.GetBlendShapeIndex("happy")>=0);
        if(face)FishExpressions.Build(face.sharedMesh);
    }
    public static void Split()
    {
        var m=(ModelImporter)AssetImporter.GetAtPath(Source);
        if (m.clipAnimations.Length==4) return;
        ModelImporterClipAnimation Cut(string name,int first,int last,bool loop=false)
        {
            var clip = m.defaultClipAnimations[0];
            clip.name = name;
            clip.firstFrame = first;
            clip.lastFrame = last;
            clip.loopTime = loop;
            clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
            clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
            return clip;
        }
        m.clipAnimations = new[] {Cut("Idle",0,72,true),Cut("Walk",73,97,true),
            Cut("Jump",98,146),Cut("Stomp",147,266)};
        m.SaveAndReimport();
    }
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Private/")) return;
        var t = (TextureImporter)assetImporter;
        t.maxTextureSize = assetPath.EndsWith("head.png") || assetPath.EndsWith("hair.png") ? 2048 : 1024;
        t.sRGBTexture = !assetPath.EndsWith("headWidth.png");
        t.textureCompression=TextureImporterCompression.CompressedHQ;
        t.alphaIsTransparency = assetPath.EndsWith("expression.png");
        t.mipmapEnabled = true;
    }
}
