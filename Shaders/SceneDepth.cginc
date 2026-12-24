#if defined(UNITY_REVERSED_Z)
	#define CAM2_FAR_DEPTH 0.0
#else
	#define CAM2_FAR_DEPTH 1.0
#endif

#ifdef CAM2_DEPTH_MS
	Texture2DMS<float> _SceneDepth;
	float readDepth(int2 pixel, uint sampleIndex) { return _SceneDepth.Load(pixel, sampleIndex); }
#else
	Texture2D<float> _SceneDepth;
	float readDepth(int2 pixel, uint sampleIndex) { return _SceneDepth.Load(int3(pixel, 0)); }
#endif

// URP can resolve the camera color at a different resolution from the depth attachment.
int2 scenePixel(float2 uv, out uint samples) {
	uint width, height;
	#ifdef CAM2_DEPTH_MS
		_SceneDepth.GetDimensions(width, height, samples);
	#else
		_SceneDepth.GetDimensions(width, height);
		samples = 1;
	#endif
	return int2(uv * float2(width, height));
}

float sceneCoverage(float2 uv) {
	uint samples;
	int2 pixel = scenePixel(uv, samples);
	float covered = 0;
	for(uint i = 0; i < samples; i++)
		covered += readDepth(pixel, i) != CAM2_FAR_DEPTH;
	return covered / samples;
}

float nearestSceneDepth(float2 uv) {
	uint samples;
	int2 pixel = scenePixel(uv, samples);
	float depth = CAM2_FAR_DEPTH;
	for(uint i = 0; i < samples; i++) {
		#if defined(UNITY_REVERSED_Z)
			depth = max(depth, readDepth(pixel, i));
		#else
			depth = min(depth, readDepth(pixel, i));
		#endif
	}
	return depth;
}
