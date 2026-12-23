#if defined(UNITY_REVERSED_Z)
	#define CAM2_FAR_DEPTH 0.0
#else
	#define CAM2_FAR_DEPTH 1.0
#endif

#ifdef CAM2_DEPTH_MS
	Texture2DMS<float> _SceneDepth;
	uint sampleCount() {
		uint width, height, samples;
		_SceneDepth.GetDimensions(width, height, samples);
		return samples;
	}
	float readDepth(int2 pixel, uint sampleIndex) { return _SceneDepth.Load(pixel, sampleIndex); }
#else
	Texture2D<float> _SceneDepth;
	uint sampleCount() { return 1; }
	float readDepth(int2 pixel, uint sampleIndex) { return _SceneDepth.Load(int3(pixel, 0)); }
#endif

float sceneCoverage(int2 pixel) {
	uint samples = sampleCount();
	float covered = 0;
	for(uint i = 0; i < samples; i++)
		covered += readDepth(pixel, i) != CAM2_FAR_DEPTH;
	return covered / samples;
}

float nearestSceneDepth(int2 pixel) {
	uint samples = sampleCount();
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
