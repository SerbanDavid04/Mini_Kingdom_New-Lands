//////////////////////////////////////////
//
// NOTE: This is *not* a valid shader file
//
///////////////////////////////////////////
Shader "Custom/Directional" {
Properties {
_MainTex ("Main Texture", 2D) = "black" { }
_Direction ("Direction", Vector) = (8,8,0,0)
}
SubShader {
 Tags { "QUEUE" = "Transparent" }
 Pass {
  Tags { "QUEUE" = "Transparent" }
  Blend SrcAlpha One, SrcAlpha One
  ZClip Off
  ZWrite Off
  GpuProgramID 31560
Program "vp" {
SubProgram "d3d9 " {
"// shader disassembly not supported on DXBC"
}
}
Program "fp" {
SubProgram "d3d9 " {
"// shader disassembly not supported on DXBC"
}
}
}
}
}