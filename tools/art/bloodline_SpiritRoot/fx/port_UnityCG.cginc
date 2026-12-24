float4x4 UNITY_MATRIX_MVP_;
float4 UnityObjectToClipPos(float4 v){return mul(UNITY_MATRIX_MVP_,float4(v.xyz,1));}
float LinearToGammaSpaceExact(float value){ if(value<=0.0F)return 0.0F; else if(value<=0.0031308F)return 12.92F*value; else if(value<1.0F)return 1.055F*pow(value,0.4166667F)-0.055F; else return pow(value,0.45454545F);}
float3 GammaToLinearSpace(float3 c){return c*(c*(c*0.305306011+0.682171111)+0.012522878);}
