"""
Construcción del modelo ResNet-50 preentrenado y adaptado
a la clasificación de 3 clases histopatológicas.
"""
import torch.nn as nn
from torchvision import models
from torchvision.models import ResNet50_Weights

from src.constants.config import NUM_CLASSES, DEVICE


def build_model(freeze_backbone: bool = True) -> nn.Module:
    """
    Carga ResNet-50 preentrenada en ImageNet y reemplaza la capa final (fc)
    por una adaptada a NUM_CLASSES.

    freeze_backbone=True congela todas las capas convolucionales,
    dejando entrenable solo la nueva cabeza (fc). Útil para las primeras
    épocas (transfer learning por etapas / fine-tuning progresivo).
    """
    model = models.resnet50(weights=ResNet50_Weights.IMAGENET1K_V2)

    if freeze_backbone:
        for param in model.parameters():
            param.requires_grad = False

    # Reemplazo de la cabeza clasificadora
    in_features = model.fc.in_features
    model.fc = nn.Sequential(
        nn.Dropout(p=0.4),
        nn.Linear(in_features, 256),
        nn.ReLU(inplace=True),
        nn.Dropout(p=0.3),
        nn.Linear(256, NUM_CLASSES),
    )

    model = model.to(DEVICE)
    return model


def unfreeze_layers(model: nn.Module, from_layer: str = "layer3"):
    """
    Descongela progresivamente el backbone a partir de una capa dada,
    para fine-tuning más profundo tras el entrenamiento inicial de la cabeza.
    Orden de capas en ResNet-50: conv1, bn1, layer1, layer2, layer3, layer4, fc
    """
    unfreeze = False
    for name, child in model.named_children():
        if name == from_layer:
            unfreeze = True
        if unfreeze:
            for param in child.parameters():
                param.requires_grad = True
    return model
