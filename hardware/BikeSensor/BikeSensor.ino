// Firmware para o jogo: contato passivo entre D27/GPIO27 e GND.
// No jogo, configurar 1 pulso por ciclo para a instalacao ja calibrada.
// Monitor Serial e jogo usam a mesma porta: fechar o monitor antes de jogar.
#include <Arduino.h>

constexpr uint8_t SENSOR_PIN = 27;
constexpr uint32_t FASTEST_CYCLE_US = 60000000 / 200; // 200 RPM no jogo
constexpr uint32_t MIN_PULSE_GUARD_US = FASTEST_CYCLE_US / 8;
constexpr uint32_t REPORT_INTERVAL_MS = 100;
constexpr uint32_t MIN_STOP_TIMEOUT_US = 1500000;
constexpr uint32_t MAX_STOP_TIMEOUT_US = 8000000;

portMUX_TYPE pulseLock = portMUX_INITIALIZER_UNLOCKED;
volatile uint32_t pulseCount = 0;
volatile uint32_t lastPulseUs = 0;
volatile uint32_t pulsePeriodUs = 0;
volatile bool hasPulse = false;
volatile bool awaitingResume = false;
uint32_t lastReportMs = 0;

// A placa nao conhece a calibracao do perfil (1 a 8 pulsos por ciclo).
// Com ritmo conhecido, rejeitar repiques no primeiro terco do periodo,
// sem bloquear uma volta de 300 ms mesmo apos uma pedalada muito lenta.
uint32_t IRAM_ATTR pulseGuardUs(uint32_t period) {
  const uint32_t guard = period / 3;
  if (guard < MIN_PULSE_GUARD_US) return MIN_PULSE_GUARD_US;
  return guard > FASTEST_CYCLE_US ? FASTEST_CYCLE_US : guard;
}

// Duas voltas sem novo contato indicam parada; limites mantem a resposta util
// nos ritmos testados. Sem intervalo anterior, aguardar uma segunda volta.
uint32_t IRAM_ATTR stopTimeoutUs(uint32_t period) {
  if (period == 0 || period >= MAX_STOP_TIMEOUT_US / 2) {
    return MAX_STOP_TIMEOUT_US;
  }
  const uint32_t doubled = period * 2;
  return doubled < MIN_STOP_TIMEOUT_US ? MIN_STOP_TIMEOUT_US : doubled;
}

void IRAM_ATTR onPassage() {
  const uint32_t now = micros();
  portENTER_CRITICAL_ISR(&pulseLock);
  const uint32_t elapsed = now - lastPulseUs;

  if (!hasPulse || awaitingResume || elapsed >= pulseGuardUs(pulsePeriodUs)) {
    // A primeira passagem apos uma parada e uma referencia, nao uma volta
    // de dezenas de segundos. A seguinte volta volta a fornecer o ritmo.
    pulsePeriodUs = hasPulse && !awaitingResume && elapsed < stopTimeoutUs(pulsePeriodUs)
      ? elapsed : 0;
    lastPulseUs = now;
    hasPulse = true;
    awaitingResume = false;
    ++pulseCount;
  }
  portEXIT_CRITICAL_ISR(&pulseLock);
}

void setup() {
  pinMode(SENSOR_PIN, INPUT_PULLUP);
  Serial.begin(115200);
  attachInterrupt(digitalPinToInterrupt(SENSOR_PIN), onPassage, FALLING);
}

void loop() {
  const uint32_t now = millis();
  // O maior pacote BIKE1 cabe em 48 bytes; nao bloquear a leitura do sensor.
  if (now - lastReportMs < REPORT_INTERVAL_MS || Serial.availableForWrite() < 48) {
    return;
  }
  lastReportMs = now;

  portENTER_CRITICAL(&pulseLock);
  const uint32_t count = pulseCount;
  const uint32_t period = pulsePeriodUs;
  const uint32_t age = micros() - lastPulseUs;
  if (hasPulse && age >= stopTimeoutUs(period)) {
    awaitingResume = true;
  }
  const bool waiting = awaitingResume;
  portEXIT_CRITICAL(&pulseLock);

  const bool moving = !waiting && period >= MIN_PULSE_GUARD_US &&
    period < MAX_STOP_TIMEOUT_US && age < stopTimeoutUs(period);

  // Contrato ja lido pelo jogo: tempo em ms, intervalo em MICROSEGUNDOS.
  // A suavizacao e a conversao para RPM ficam no leitor do Unity.
  Serial.printf("BIKE1,%lu,%lu,%lu,%u\n",
    static_cast<unsigned long>(now),
    static_cast<unsigned long>(count),
    static_cast<unsigned long>(moving ? period : 0),
    moving ? 1u : 0u);
}
