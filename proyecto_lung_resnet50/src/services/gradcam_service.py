"""
Grad-CAM sobre la última capa convolucional de ResNet-50 (layer4)
para generar mapas de calor que expliquen la decisión del modelo.
"""
import os

import cv2
import torch
import numpy as np
from PIL import Image

from src.constants.config import (
    DEVICE, IMG_SIZE, IMAGENET_MEAN, IMAGENET_STD,
    CLASS_NAMES, GRADCAM_DIR
)
from src.databases.dataset import get_transforms


class GradCAM:
    def __init__(self, model, target_layer_name: str = "layer4"):
        self.model = model.eval()
        self.gradients = None
        self.activations = None

        target_layer = dict(self.model.named_modules())[target_layer_name]
        target_layer.register_forward_hook(self._save_activation)
        target_layer.register_full_backward_hook(self._save_gradient)

    def _save_activation(self, module, input, output):
        self.activations = output.detach()

    def _save_gradient(self, module, grad_input, grad_output):
        self.gradients = grad_output[0].detach()

    def generate(self, input_tensor, class_idx=None):
        input_tensor = input_tensor.to(DEVICE)
        output = self.model(input_tensor)

        if class_idx is None:
            class_idx = output.argmax(dim=1).item()

        self.model.zero_grad()
        output[0, class_idx].backward()

        # Global average pooling de los gradientes -> pesos por canal
        weights = self.gradients.mean(dim=(2, 3), keepdim=True)
        cam = (weights * self.activations).sum(dim=1, keepdim=True)
        cam = torch.relu(cam)

        cam = cam.squeeze().cpu().numpy()
        cam = cv2.resize(cam, (IMG_SIZE, IMG_SIZE))
        cam = (cam - cam.min()) / (cam.max() - cam.min() + 1e-8)

        return cam, class_idx, torch.softmax(output, dim=1)[0, class_idx].item()


def overlay_heatmap(cam: np.ndarray, original_image: Image.Image) -> np.ndarray:
    """Superpone el mapa de calor Grad-CAM sobre la imagen original."""
    original = np.array(original_image.resize((IMG_SIZE, IMG_SIZE)))
    heatmap = cv2.applyColorMap(np.uint8(255 * cam), cv2.COLORMAP_JET)
    heatmap = cv2.cvtColor(heatmap, cv2.COLOR_BGR2RGB)

    overlay = np.uint8(0.5 * original + 0.5 * heatmap)
    return overlay


def explain_image(model, image_path: str, save_name: str = None):
    """
    Ejecuta Grad-CAM sobre una imagen y guarda:
    - imagen original
    - mapa de calor
    - superposición
    en output/gradcam/
    """
    _, eval_tf = get_transforms()

    original_image = Image.open(image_path).convert("RGB")
    input_tensor = eval_tf(original_image).unsqueeze(0)

    gradcam = GradCAM(model, target_layer_name="layer4")
    cam, class_idx, confidence = gradcam.generate(input_tensor)

    overlay = overlay_heatmap(cam, original_image)
    predicted_class = CLASS_NAMES[class_idx]

    if save_name is None:
        save_name = os.path.splitext(os.path.basename(image_path))[0]

    out_path = os.path.join(GRADCAM_DIR, f"{save_name}_{predicted_class}.png")
    cv2.imwrite(out_path, cv2.cvtColor(overlay, cv2.COLOR_RGB2BGR))

    print(f"Predicción: {predicted_class} (confianza: {confidence:.2%}) -> {out_path}")
    return predicted_class, confidence, out_path
