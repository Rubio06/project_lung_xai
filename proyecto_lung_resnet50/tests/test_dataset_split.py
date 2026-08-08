import os
import tempfile
import unittest

from src.databases.dataset import split_dataset


class SplitDatasetTests(unittest.TestCase):
    def test_split_dataset_clears_previous_outputs_before_copying(self):
        with tempfile.TemporaryDirectory() as tmp_dir:
            source_dir = os.path.join(tmp_dir, "source")
            dest_dir = os.path.join(tmp_dir, "data")
            os.makedirs(os.path.join(source_dir, "adenocarcinoma"), exist_ok=True)

            for i in range(10):
                open(
                    os.path.join(source_dir, "adenocarcinoma", f"img_{i}.jpg"), "w"
                ).close()

            for split_name in ["train", "val", "test"]:
                out_dir = os.path.join(dest_dir, split_name, "adenocarcinoma")
                os.makedirs(out_dir, exist_ok=True)
                open(os.path.join(out_dir, "stale.jpg"), "w").close()

            split_dataset(source_dir, dest_dir, train_ratio=0.7, val_ratio=0.15)

            self.assertEqual(
                len(os.listdir(os.path.join(dest_dir, "train", "adenocarcinoma"))), 7
            )
            self.assertEqual(
                len(os.listdir(os.path.join(dest_dir, "val", "adenocarcinoma"))), 1
            )
            self.assertEqual(
                len(os.listdir(os.path.join(dest_dir, "test", "adenocarcinoma"))), 2
            )
            self.assertFalse(
                os.path.exists(
                    os.path.join(dest_dir, "train", "adenocarcinoma", "stale.jpg")
                )
            )


if __name__ == "__main__":
    unittest.main()
