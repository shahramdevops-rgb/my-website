# Local embedding model

`multilingual-e5-small` turns a text into 384 numbers, so that texts with a similar meaning get similar numbers
(P12-T1, ADR-014). It runs inside the API with ONNX Runtime. The files are not in git; fetch them once after a clone:

```powershell
dotnet msbuild models/embedding-model.proj
```

| File | From | Licence |
|---|---|---|
| `model.onnx` (118 MB, int8) | [Xenova/multilingual-e5-small](https://huggingface.co/Xenova/multilingual-e5-small): the model below, converted to ONNX and quantized | MIT (the original's; the conversion names no other) |
| `sentencepiece.bpe.model` (5 MB) | [intfloat/multilingual-e5-small](https://huggingface.co/intfloat/multilingual-e5-small) | MIT |

Paper: *Multilingual E5 Text Embeddings: A Technical Report*, Wang et al., 2024 (arXiv:2402.05672).

**Why this quantized file and not the one in intfloat's repository:** that one uses the full int8 range (−127…127) and is
made for CPUs with VNNI instructions. On a CPU without them, two products are added in 16 bits and can overflow, so the
vectors would be wrong without any error. This one stays within −64…64 and is right on every x86-64 CPU.

**Changing the model** makes every stored vector useless (another model = other numbers): re-index everything.
