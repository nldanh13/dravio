// Free space the system will let this app use for content it can re-download.
// volumeAvailableCapacityForImportantUsage includes purgeable space that iOS
// frees on demand, matching what Settings → iPhone Storage shows. Returns -1
// when unavailable so the caller falls back to I/O errors instead of blocking.
#import <Foundation/Foundation.h>

extern "C" long long DravioFreeDiskBytes(const char *path)
{
    @autoreleasepool {
        if (path == NULL) return -1;
        NSURL *url = [NSURL fileURLWithPath:[NSString stringWithUTF8String:path]];
        NSError *error = nil;
        NSDictionary *values = [url resourceValuesForKeys:@[NSURLVolumeAvailableCapacityForImportantUsageKey] error:&error];
        NSNumber *bytes = values[NSURLVolumeAvailableCapacityForImportantUsageKey];
        return bytes == nil ? -1 : bytes.longLongValue;
    }
}
