// Last edited: 2026-10-27
using UnityEngine;
using System;
using UnityEngine.Rendering;

namespace Porkychopie {
    public static class MaterialExten {
        public enum SurfaceType {
            Opaque,
            Transparent
        }
        public enum BlendMode {
            Alpha,
            Premultiply,
            Additive,
            Multiply
        }
        [Serializable]
        public enum RenderFace {
            Both,
            Back,
            Front
        }

        public static void SetRenderFace(this Material mat,RenderFace renderFace) {
            mat.SetFloat("_Cull",(float)renderFace);
        }

        public static void SetSurfaceType(this Material mat,SurfaceType type) {
            if(type == SurfaceType.Transparent) {
                mat.SetFloat("_Surface",(float)SurfaceType.Transparent);
                mat.SetFloat("_Blend",(float)BlendMode.Alpha);
            } else {
                mat.SetFloat("_Surface",(float)SurfaceType.Opaque);
            }
            SetupMaterialBlendMode(mat);
        }
        public static void SetupMaterialBlendMode(Material material) {
            if(material == null)
                throw new ArgumentNullException("material");
            bool alphaClip = material.GetFloat("_AlphaClip") == 1;
            if(alphaClip)
                material.EnableKeyword("_ALPHATEST_ON");
            else
                material.DisableKeyword("_ALPHATEST_ON");
            SurfaceType surfaceType = (SurfaceType)material.GetFloat("_Surface");
            if(surfaceType == 0) {
                material.SetOverrideTag("RenderType","");
                material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.Zero);
                material.SetInt("_ZWrite",1);
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = -1;
                material.SetShaderPassEnabled("ShadowCaster",true);
            } else {
                BlendMode blendMode = (BlendMode)material.GetFloat("_Blend");
                switch(blendMode) {
                    case BlendMode.Alpha:
                    material.SetOverrideTag("RenderType","Transparent");
                    material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite",0);
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster",false);
                    break;
                    case BlendMode.Premultiply:
                    material.SetOverrideTag("RenderType","Transparent");
                    material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetInt("_ZWrite",0);
                    material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster",false);
                    break;
                    case BlendMode.Additive:
                    material.SetOverrideTag("RenderType","Transparent");
                    material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.One);
                    material.SetInt("_ZWrite",0);
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster",false);
                    break;
                    case BlendMode.Multiply:
                    material.SetOverrideTag("RenderType","Transparent");
                    material.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.DstColor);
                    material.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.Zero);
                    material.SetInt("_ZWrite",0);
                    material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    material.SetShaderPassEnabled("ShadowCaster",false);
                    break;
                }
            }
        }
    }
}
