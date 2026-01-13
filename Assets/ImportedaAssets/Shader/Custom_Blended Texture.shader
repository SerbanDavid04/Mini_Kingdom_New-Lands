//////////////////////////////////////////
//
// NOTE: This is *not* a valid shader file
//
///////////////////////////////////////////
Shader "Custom/Blended Texture" {
Properties {
[Enum(UnityEngine.Rendering.BlendMode)] SrcBlend ("Source blend", Float) = 5
[Enum(UnityEngine.Rendering.BlendMode)] DstBlend ("Destination blend", Float) = 10
_MainTex ("Main Texture", 2D) = "white" { }
_Color ("Color", Color) = (0,1,0,1)
[MaterialToggle] UseAmbient ("UseAmbient", Float) = 0
}
SubShader {
 Tags { "CanUseSpriteAtlas" = "true" "IGNOREPROJECTOR" = "true" "PreviewType" = "Plane" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
 Pass {
  Tags { "CanUseSpriteAtlas" = "true" "IGNOREPROJECTOR" = "true" "PreviewType" = "Plane" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
  Blend Zero Zero, Zero One
  ZClip Off
  ZWrite Off
  Cull Off
  Fog {
   Mode Off
  }
  GpuProgramID 60403
Program "vp" {
SubProgram "d3d9 " {
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d11 " {
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d9 " {
Keywords { "USEAMBIENT_ON" }
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d11 " {
Keywords { "USEAMBIENT_ON" }
"// shader disassembly not supported on DXBC"
}
}
Program "fp" {
SubProgram "d3d9 " {
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d11 " {
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d9 " {
Keywords { "USEAMBIENT_ON" }
"// shader disassembly not supported on DXBC"
}
SubProgram "d3d11 " {
Keywords { "USEAMBIENT_ON" }
"// shader disassembly not supported on DXBC"
}
}
}
}
}