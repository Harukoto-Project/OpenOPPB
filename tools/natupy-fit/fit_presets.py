import argparse
import importlib
import json
import math
import os
import sys
from pathlib import Path

import numpy as np
from scipy.optimize import minimize

VOLUMES = (100, 200, 300, 400, 534.21, 635.07, 743.54, 859.93, 984.55)
CONDITIONS = ("none", "bra", "sports", "bikini")
DT = 1.0 / 60.0
MODES = ("walk", "run", "jump", "stop")


def drive(t, mode, rest):
    d = list(rest)
    if mode in ("walk", "run"):
        hz = 1.9 if mode == "walk" else 2.9
        phase = 2.0 * math.pi * hz * t
        amp = 1.8 if mode == "walk" else 4.2
        d[1] += amp * math.sin(phase)
        d[0] += (0.25 if mode == "walk" else 0.0) * math.sin(phase * 0.5)
        d[4] = 0.65 * math.sin(phase)
        d[7] = 1.2 * math.cos(phase)
        return d, 0.45 * math.sin(phase)
    if mode == "jump":
        if 0.25 <= t < 0.58:
            d[1] += 7.0
        elif 0.58 <= t < 0.64:
            d[1] -= 18.0
        return d, 0.0
    if 0.0 <= t < DT:
        d[1] += 12.0
    return d, 0.0


def sample(SwayModel, rest, volume, condition, mode, seconds):
    model = SwayModel(float(volume), condition, adult=True)
    values = []
    accelerations = []
    count = int(round(seconds / DT))
    for i in range(count):
        d, arm = drive(i * DT, mode, rest)
        values.append(model.step(DT, d, arm)["N3"])
        accelerations.append(-(d[1] - rest[1]))
    return np.asarray(values), np.asarray(accelerations)


def peak(values):
    return float(np.max(np.linalg.norm(values, axis=1)))


def envelope_decay(values):
    signal = np.abs(values[:, 1] if values.ndim > 1 else values)
    peaks = []
    for i in range(1, len(signal) - 1):
        if signal[i] > signal[i - 1] and signal[i] >= signal[i + 1]:
            peaks.append((i * DT, signal[i]))
    if len(peaks) < 3:
        return 0.0
    peaks = peaks[-min(8, len(peaks)):]
    t = np.asarray([p[0] for p in peaks])
    y = np.log(np.maximum(np.asarray([p[1] for p in peaks]), 1e-8))
    slope = np.polyfit(t, y, 1)[0]
    return max(0.0, float(-slope))


def simulate(acc_y, omega0_hz, zeta, gain):
    omega = 2.0 * math.pi * omega0_hz
    x = 0.0
    v = 0.0
    out = np.empty(len(acc_y), dtype=float)
    for i, acceleration in enumerate(acc_y):
        v += (-2.0 * zeta * omega * v - omega * omega * x - gain * acceleration) * DT
        x += v * DT
        out[i] = x
    return out


def fit_one(responses):
    targets = {mode: peak(values) for mode, (values, _) in responses.items() if mode != "stop"}
    stop_target = envelope_decay(responses["stop"][0])
    scale = max(float(np.mean(list(targets.values()))), 1e-5)
    decay_scale = max(stop_target, 0.15)

    def loss(parameters):
        omega0_hz, zeta, gain = parameters
        errors = []
        for mode in ("walk", "run", "jump"):
            response = simulate(responses[mode][1], omega0_hz, zeta, gain)
            predicted = float(np.max(np.abs(response)))
            errors.append(((predicted - targets[mode]) / max(targets[mode], scale * 0.08)) ** 2)
        stop_response = simulate(responses["stop"][1], omega0_hz, zeta, gain)
        decay = envelope_decay(stop_response)
        decay_error = (decay - stop_target) / decay_scale
        after = stop_response[int(1.0 / DT):]
        tail_target = float(np.sqrt(np.mean(responses["stop"][0][int(1.0 / DT):, 1] ** 2)))
        tail_predicted = float(np.sqrt(np.mean(after ** 2))) if len(after) else 0.0
        tail_error = (tail_predicted - tail_target) / max(tail_target, scale * 0.05)
        return sum(errors) / len(errors) + 0.8 * decay_error * decay_error + 0.2 * tail_error * tail_error

    candidates = []
    for frequency in (0.5, 0.8, 1.2, 1.8, 2.6, 3.6, 5.0, 7.0):
        for damping in (0.12, 0.25, 0.4, 0.6, 0.8, 1.0):
            for amplitude in (0.002, 0.01, 0.05, 0.2, 1.0):
                candidates.append((loss((frequency, damping, amplitude)), (frequency, damping, amplitude)))
    best = min(candidates, key=lambda item: item[0])[1]
    fitted = minimize(loss, best, method="Nelder-Mead", bounds=((0.2, 8.0), (0.03, 1.2), (1e-5, 8.0)),
                      options={"maxiter": 1800, "xatol": 1e-7, "fatol": 1e-9})
    omega0_hz, zeta, gain = fitted.x
    amp_errors = {}
    for mode in ("walk", "run", "jump"):
        pred = float(np.max(np.abs(simulate(responses[mode][1], omega0_hz, zeta, gain))))
        amp_errors[mode] = abs(pred - targets[mode]) / max(targets[mode], 1e-8) * 100.0
    predicted_stop = simulate(responses["stop"][1], omega0_hz, zeta, gain)
    decay_error_pct = abs(envelope_decay(predicted_stop) - stop_target) / max(stop_target, 0.15) * 100.0
    return float(omega0_hz), float(zeta), float(gain), amp_errors, decay_error_pct


def forces(omega0_hz, zeta, size, gain):
    wn = max(0.15, min(1.0, omega0_hz / 4.0))
    gain_scale = max(0.35, min(1.4, gain / 1.5))
    return {"Pull": round(max(0.06, min(0.55, 0.08 + 0.18 * wn + 0.10 * zeta + 0.10 * gain_scale)), 6),
            "Spring": round(max(0.18, min(0.95, 0.18 + 0.68 * math.exp(-zeta * math.pi) + 0.06 * gain_scale)), 6),
            "Momentum": round(max(0.12, min(0.92, (0.16 + 0.68 * math.exp(-zeta * math.pi) + 0.06 * gain_scale) * 0.92)), 6),
            "Stiffness": round(max(0.04, min(0.48, 0.04 + 0.46 * zeta + 0.03 * gain_scale)), 6),
            "Immobile": round(max(0.12, min(0.62, 0.18 + 0.62 * zeta)), 6),
            "Gravity": round(max(0.12, min(0.58, 0.16 + 0.20 * size)), 6), "GravityFalloff": 0.28,
            "MaxAngle": round(max(30, min(60, 38 + 10 * size)), 6), "StretchMotion": 0.35,
            "MaxStretch": round(max(0.12, min(0.4, 0.18 + 0.10 * size)), 6),
            "MaxSquish": round(max(0.16, min(0.48, 0.22 + 0.12 * size)), 6),
            "Omega0Hz": round(omega0_hz, 6), "Zeta": round(zeta, 6), "Gain": round(gain, 8)}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--natupy-dir")
    parser.add_argument("--output", default="Packages/com.harukoto.openoppb/Runtime/Resources/OpenOppbNatuPyPresets.json")
    parser.add_argument("--report")
    args = parser.parse_args()
    natupy_dir = args.natupy_dir or os.environ.get("NATUPY_DIR")
    if natupy_dir:
        sys.path.insert(0, str(Path(natupy_dir) / "src"))
    natupy = importlib.import_module("natupy")
    rows = []
    reports = []
    for volume in VOLUMES:
        for condition in CONDITIONS:
            responses = {mode: sample(natupy.SwayModel, natupy.AT_REST, volume, condition, mode,
                                      3.2 if mode != "stop" else 4.0) for mode in MODES}
            omega0_hz, zeta, gain, amp_errors, decay_error = fit_one(responses)
            size = max(0.55, min(1.85, volume / 400.0))
            primary = forces(omega0_hz, zeta, size, gain)
            contained = condition in ("bra", "sports")
            water = {"Enabled": True, "SecondaryBlendWeight": round((0.20 if contained else 0.28) * (0.82 + 0.18 * min(size, 1.5)), 6),
                     "SecondaryOmegaRatio": 0.74 if contained else 0.76, "SecondaryZetaRatio": 0.73 if contained else 0.63,
                     "VolumePreserveStrength": round(max(0.62, min(0.85, 0.62 + 0.16 * min(size, 1.45))), 6),
                     "AfterglowBoost": 0.18, "SecondaryForces": forces(omega0_hz * (0.74 if contained else 0.76), zeta * (0.73 if contained else 0.63), size, gain)}
            sports = condition == "sports"
            walk, run, jump = (peak(responses[m][0]) for m in ("walk", "run", "jump"))
            entry = {"VolumeMl": volume, "Condition": condition, "LowReliability": sports,
                     "ReliabilityNote": "NatuPy作者によりスポブラ条件は信頼性が低いと注記されています。" if sports else "",
                     **{key: primary[key] for key in ("Omega0Hz", "Zeta", "Gain", "Pull", "Spring", "Momentum", "Stiffness", "Immobile", "Gravity", "GravityFalloff", "MaxAngle", "StretchMotion", "MaxStretch", "MaxSquish")},
                     "WaterBalloon": water, "WalkPeak": round(walk, 8), "RunPeak": round(run, 8), "JumpPeak": round(jump, 8),
                     "StopAfterglowSeconds": round(3.0 / max(0.1, zeta * 2.0 * math.pi * omega0_hz), 6)}
            rows.append(entry)
            reports.append({"VolumeMl": volume, "Condition": condition, "FittedOmega0Hz": round(omega0_hz, 6), "FittedZeta": round(zeta, 6),
                            "AmplitudeErrorPct": round(sum(amp_errors.values()) / 3.0, 4), "DecayErrorPct": round(decay_error, 4),
                            "WalkPeakMm": round(walk * 1000.0, 4), "RunPeakMm": round(run * 1000.0, 4), "JumpPeakMm": round(jump * 1000.0, 4)})
    Path(args.output).parent.mkdir(parents=True, exist_ok=True)
    Path(args.output).write_text(json.dumps({"Presets": rows}, ensure_ascii=False, sort_keys=True, separators=(",", ":")) + "\n", encoding="utf-8")
    if args.report:
        Path(args.report).write_text(json.dumps(reports, ensure_ascii=False, sort_keys=True, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
