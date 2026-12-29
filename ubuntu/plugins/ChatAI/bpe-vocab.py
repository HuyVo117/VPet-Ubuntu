"""Lists the pieces of a SentencePiece model as "piece<TAB>score", which sherpa-onnx needs to favour command words.

usage: bpe-vocab.py bpe.model > bpe.vocab
"""
import struct
import sys


def fields(data):
    """Yields (number, value) for the protobuf fields used by SentencePiece models."""
    pos = 0

    def varint():
        nonlocal pos
        value = shift = 0
        while True:
            byte = data[pos]
            pos += 1
            value |= (byte & 127) << shift
            shift += 7
            if byte < 128:
                return value

    while pos < len(data):
        key = varint()
        kind = key & 7
        if kind == 0:
            value = varint()
        else:
            size = {1: 8, 5: 4}.get(kind) or varint()
            value = data[pos:pos + size]
            pos += size
        yield key >> 3, value


for number, piece in fields(open(sys.argv[1], "rb").read()):
    if number == 1:
        part = dict(fields(piece))
        print(part[1].decode(), struct.unpack("<f", part.get(2, bytes(4)))[0], sep="\t")
