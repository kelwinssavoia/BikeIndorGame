#include "Arduino.h"
#include <cstdlib>
#include <fstream>
#include <iostream>
#include <stdexcept>
#include "../BikeSensor/BikeSensor.ino"

void require(bool condition, const char* message) {
  if (!condition) throw std::runtime_error(message);
}

struct Packet {
  unsigned long ms, count, period;
  unsigned moving;
};

Packet decode(const std::string& frame) {
  Packet packet{};
  require(std::sscanf(frame.c_str(), "BIKE1,%lu,%lu,%lu,%u", &packet.ms,
    &packet.count, &packet.period, &packet.moving) == 4, "Invalid BIKE1 frame");
  require(frame.size() < 48 && frame.back() == '\n', "Frame exceeds UART guard or lacks newline");
  return packet;
}

void reboot() {
  fakeTimeUs = 0;
  pulseCount = lastPulseUs = pulsePeriodUs = lastReportMs = 0;
  hasPulse = awaitingResume = false;
  Serial = SerialStub{};
  setup();
  require(configuredPin == 27 && configuredMode == INPUT_PULLUP, "Wrong sensor input");
  require(interruptPin == 27 && interruptMode == FALLING, "Wrong interrupt edge");
  require(Serial.baud == 115200, "Wrong serial rate");
}

void passage(uint64_t atUs) {
  fakeTimeUs = atUs;
  interruptHandler();
}

Packet report(uint64_t atUs, const std::string& checkpoint, std::ofstream& trace) {
  fakeTimeUs = atUs;
  const auto before = Serial.packets.size();
  loop();
  require(Serial.packets.size() == before + 1, "Missing heartbeat");
  const auto& line = Serial.packets.back();
  trace << checkpoint << '\t' << line;
  return decode(line);
}

int main(int argc, char** argv) {
  try {
    require(argc == 2, "Pass output trace path");
    std::ofstream trace(argv[1]);
    require(trace.good(), "Cannot write trace");

    reboot();
    require(report(100000, "slow-baseline", trace).moving == 0, "Cold start reports movement");
    passage(34834000);
    const auto first = report(34884000, "slow-first", trace);
    require(first.count == 1 && first.period == 0 && !first.moving, "First passage needs a second edge");
    const uint32_t slow[] = {1628,1736,1608,1583,1533,1550,1580,1631,1563,1636,1650};
    uint64_t at = 34834000;
    for (auto ms : slow) {
      at += ms * 1000;
      passage(at);
      const auto accepted = pulseCount;
      passage(at + 800); // reed bounce must not add another turn
      require(pulseCount == accepted, "Contact bounce counted as a turn");
      passage(at + 40000); // a second falling edge can outlast the old 25 ms guard
      require(pulseCount == accepted && lastPulseUs == at, "Double contact moved the reference");
      const auto p = report(at + 50000, "slow-moving", trace);
      require(p.moving == 1 && p.period == ms * 1000, "Slow trace period changed");
      passage(at + 240000);
      require(pulseCount == accepted && lastPulseUs == at, "Late echo shortened the next slow turn");
    }
    require(pulseCount == 12, "Slow trace lost turns");
    auto stopped = report(at + 3500000, "slow-stop", trace);
    require(!stopped.moving && stopped.period == 0 && stopped.count == 12, "Stopped contact advances cadence");
    // More than a full micros() rollover while stopped must not revive stale RPM.
    const uint64_t resumed = at + (uint64_t{1} << 32) + 600000;
    require(!report(resumed - 100000, "slow-long-stop", trace).moving, "Old RPM revived after micros rollover");
    passage(resumed);
    require(report(resumed + 50000, "slow-resume-first", trace).period == 0, "Pause became a slow turn");
    passage(resumed + 1000000);
    auto restarted = report(resumed + 1050000, "slow-resume-second", trace);
    require(restarted.moving && restarted.period == 1000000 && restarted.count == 14, "Resume did not recover 60 RPM");

    reboot();
    report(100000, "fast-baseline", trace);
    at = 355859000;
    passage(at);
    report(at + 50000, "fast-first", trace);
    const uint32_t fast[] = {510,447,440,426,433,435,427,435,475};
    for (auto ms : fast) {
      at += ms * 1000;
      passage(at);
      const auto p = report(at + 50000, "fast-moving", trace);
      require(p.moving && p.period == ms * 1000, "Fast trace lost its period");
      passage(at + 80000);
      require(lastPulseUs == at, "Echo shortened the next fast turn");
    }
    require(pulseCount == 10, "Fast trace lost turns");
    require(report(at + 1499999, "fast-coasting", trace).moving, "Premature fast stop");
    require(!report(at + 1600000, "fast-stop", trace).moving, "Fast stop not detected");
    passage(at + 2000000);
    require(!report(at + 2050000, "fast-resume-first", trace).moving, "Short pause polluted cadence");
    passage(at + 2447000);
    require(report(at + 2497000, "fast-resume-second", trace).period == 447000, "Fast resume period wrong");

    // A pulse interval spanning micros rollover still measures the real duration.
    reboot();
    report(100000, "wrap-baseline", trace);
    at = (uint64_t{1} << 32) - 200000;
    passage(at);
    report(at + 50000, "wrap-first", trace);
    passage(at + 500000);
    auto wrapped = report(at + 550000, "wrap-second", trace);
    require(wrapped.moving && wrapped.period == 500000, "Interval broke across micros rollover");

    // Insufficient TX space must not block, emit a partial line or lose ISR edges.
    Serial.space = 0;
    const auto frames = Serial.packets.size();
    fakeTimeUs += 500000;
    loop();
    require(Serial.packets.size() == frames, "Wrote a partial packet into a full UART");
    passage(fakeTimeUs);
    Serial.space = 128;
    require(report(fakeTimeUs + 50000, "wrap-backpressure", trace).count == 3, "UART backpressure lost contact");

    // Do not lock a rider into a slow pace or assume one magnet per cycle.
    reboot();
    passage(1000000);
    passage(2600000);
    passage(2899999);
    require(pulseCount == 2, "Late echo during a slow turn");
    passage(2900000);
    require(pulseCount == 3 && pulsePeriodUs == 300000, "Lost 200 RPM after slow turn");
    reboot();
    for (int i = 0; i < 9; ++i) passage(1000000 + i * 37500);
    require(pulseCount == 9 && pulsePeriodUs == 37500, "Lost pulses at eight contacts per cycle");

    std::cout << "PASS: slow/fast traces, double contacts, 1-8 pulses/cycle, stop/resume, clock rollover and UART backpressure\n";
    return EXIT_SUCCESS;
  } catch (const std::exception& e) {
    std::cerr << "FAIL: " << e.what() << '\n';
    return EXIT_FAILURE;
  }
}
