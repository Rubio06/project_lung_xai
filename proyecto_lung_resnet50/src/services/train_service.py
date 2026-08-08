"""
Bucle de entrenamiento, validación y evaluación final con métricas.
"""
import os
import copy
import time
import json

import torch
import torch.nn as nn
from sklearn.metrics import (
    accuracy_score,
    balanced_accuracy_score,
    classification_report,
    confusion_matrix,
    f1_score,
    precision_recall_fscore_support,
    precision_score,
    recall_score,
    roc_auc_score,
)
import matplotlib.pyplot as plt
import numpy as np

from src.constants.config import (
    DEVICE, NUM_EPOCHS, LEARNING_RATE, WEIGHT_DECAY,
    FREEZE_EPOCHS, MODEL_PATH, METRICS_DIR, CLASS_NAMES
)
from src.services.model_service import unfreeze_layers


def train_model(model, dataloaders, class_to_idx):
    criterion = nn.CrossEntropyLoss()
    optimizer = torch.optim.Adam(
        filter(lambda p: p.requires_grad, model.parameters()),
        lr=LEARNING_RATE, weight_decay=WEIGHT_DECAY
    )
    scheduler = torch.optim.lr_scheduler.ReduceLROnPlateau(
        optimizer, mode="min", factor=0.5, patience=3
    )

    best_model_wts = copy.deepcopy(model.state_dict())
    best_val_loss = float("inf")
    history = {"train_loss": [], "val_loss": [], "train_acc": [], "val_acc": []}

    for epoch in range(NUM_EPOCHS):
        start = time.time()

        # Fine-tuning progresivo: descongelar backbone tras FREEZE_EPOCHS
        if epoch == FREEZE_EPOCHS:
            print(">> Descongelando capas más profundas (layer3, layer4) para fine-tuning...")
            model = unfreeze_layers(model, from_layer="layer3")
            optimizer = torch.optim.Adam(
                filter(lambda p: p.requires_grad, model.parameters()),
                lr=LEARNING_RATE / 10, weight_decay=WEIGHT_DECAY
            )

        for phase in ["train", "val"]:
            model.train() if phase == "train" else model.eval()

            running_loss, running_corrects, total = 0.0, 0, 0

            for inputs, labels in dataloaders[phase]:
                inputs, labels = inputs.to(DEVICE), labels.to(DEVICE)
                optimizer.zero_grad()

                with torch.set_grad_enabled(phase == "train"):
                    outputs = model(inputs)
                    loss = criterion(outputs, labels)
                    _, preds = torch.max(outputs, 1)

                    if phase == "train":
                        loss.backward()
                        optimizer.step()

                running_loss += loss.item() * inputs.size(0)
                running_corrects += torch.sum(preds == labels.data)
                total += inputs.size(0)

            epoch_loss = running_loss / total
            epoch_acc = running_corrects.double().item() / total
            history[f"{phase}_loss"].append(epoch_loss)
            history[f"{phase}_acc"].append(epoch_acc)

            if phase == "val":
                scheduler.step(epoch_loss)
                if epoch_loss < best_val_loss:
                    best_val_loss = epoch_loss
                    best_model_wts = copy.deepcopy(model.state_dict())
                    torch.save(best_model_wts, MODEL_PATH)

            print(f"Epoch {epoch+1}/{NUM_EPOCHS} [{phase}] "
                  f"loss={epoch_loss:.4f} acc={epoch_acc:.4f}")

        print(f"  tiempo época: {time.time()-start:.1f}s\n")

    model.load_state_dict(best_model_wts)
    _plot_history(history)
    print(f"\nMejor modelo guardado en: {MODEL_PATH}")
    return model, history


def _plot_history(history):
    fig, axes = plt.subplots(1, 2, figsize=(12, 4))
    axes[0].plot(history["train_loss"], label="train")
    axes[0].plot(history["val_loss"], label="val")
    axes[0].set_title("Loss"); axes[0].legend()

    axes[1].plot(history["train_acc"], label="train")
    axes[1].plot(history["val_acc"], label="val")
    axes[1].set_title("Accuracy"); axes[1].legend()

    plt.tight_layout()
    plt.savefig(os.path.join(METRICS_DIR, "training_curves.png"))
    plt.close()


def summarize_evaluation_metrics(y_true, y_pred, y_prob, class_names):
    y_true = np.array(y_true)
    y_pred = np.array(y_pred)
    y_prob = np.array(y_prob)

    precision, recall, f1, support = precision_recall_fscore_support(
        y_true,
        y_pred,
        labels=np.arange(len(class_names)),
        zero_division=0,
    )

    per_class = {}
    for idx, name in enumerate(class_names):
        per_class[name] = {
            "precision": float(precision[idx]),
            "recall": float(recall[idx]),
            "f1": float(f1[idx]),
            "support": int(support[idx]),
        }

    metrics = {
        "accuracy": float(accuracy_score(y_true, y_pred)),
        "balanced_accuracy": float(balanced_accuracy_score(y_true, y_pred)),
        "macro_precision": float(precision_score(y_true, y_pred, average="macro", zero_division=0)),
        "macro_recall": float(recall_score(y_true, y_pred, average="macro", zero_division=0)),
        "macro_f1": float(f1_score(y_true, y_pred, average="macro", zero_division=0)),
        "weighted_precision": float(precision_score(y_true, y_pred, average="weighted", zero_division=0)),
        "weighted_recall": float(recall_score(y_true, y_pred, average="weighted", zero_division=0)),
        "weighted_f1": float(f1_score(y_true, y_pred, average="weighted", zero_division=0)),
        "per_class": per_class,
        "roc_auc": None,
    }

    if y_prob.ndim == 2 and y_prob.shape[1] >= 2:
        try:
            metrics["roc_auc"] = float(
                roc_auc_score(y_true, y_prob, multi_class="ovr", average="macro")
            )
        except ValueError:
            metrics["roc_auc"] = None

    return metrics


def evaluate_model(model, test_loader):
    model.eval()
    all_preds, all_labels, all_probs = [], [], []

    with torch.no_grad():
        for inputs, labels in test_loader:
            inputs = inputs.to(DEVICE)
            outputs = model(inputs)
            probs = torch.softmax(outputs, dim=1)
            _, preds = torch.max(outputs, 1)
            all_preds.extend(preds.cpu().numpy())
            all_labels.extend(labels.cpu().numpy())
            all_probs.extend(probs.cpu().numpy())

    report = classification_report(all_labels, all_preds, target_names=CLASS_NAMES, output_dict=True, zero_division=0)
    cm = confusion_matrix(all_labels, all_preds)
    eval_metrics = summarize_evaluation_metrics(all_labels, all_preds, all_probs, CLASS_NAMES)

    print(classification_report(all_labels, all_preds, target_names=CLASS_NAMES, zero_division=0))
    print("\nMétricas adicionales de evaluación:")
    for key, value in eval_metrics.items():
        if key == "per_class":
            continue
        if value is None:
            print(f"  {key}: n/a")
        else:
            print(f"  {key}: {value:.4f}")

    with open(os.path.join(METRICS_DIR, "classification_report.json"), "w") as f:
        json.dump(report, f, indent=2)

    with open(os.path.join(METRICS_DIR, "evaluation_metrics.json"), "w") as f:
        json.dump(eval_metrics, f, indent=2)

    _plot_confusion_matrix(cm)
    return report, cm


def _plot_confusion_matrix(cm):
    fig, ax = plt.subplots(figsize=(6, 5))
    im = ax.imshow(cm, cmap="Blues")
    ax.set_xticks(range(len(CLASS_NAMES)))
    ax.set_yticks(range(len(CLASS_NAMES)))
    ax.set_xticklabels(CLASS_NAMES, rotation=45, ha="right")
    ax.set_yticklabels(CLASS_NAMES)
    ax.set_xlabel("Predicho"); ax.set_ylabel("Real")
    ax.set_title("Matriz de confusión")

    for i in range(cm.shape[0]):
        for j in range(cm.shape[1]):
            ax.text(j, i, str(cm[i, j]), ha="center", va="center",
                    color="white" if cm[i, j] > cm.max()/2 else "black")

    fig.colorbar(im)
    plt.tight_layout()
    plt.savefig(os.path.join(METRICS_DIR, "confusion_matrix.png"))
    plt.close()
