#import <Foundation/Foundation.h>

// QA only. Report the system pressure category without collecting device identifiers.
extern "C" int TermsThermalState()
{
    return (int)NSProcessInfo.processInfo.thermalState;
}
