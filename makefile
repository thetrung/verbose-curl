VPM ?= vpm

.PHONY: install build test clean

install:
	$(VPM) install

build: install
	$(VPM) build

test: install
	$(VPM) test

clean:
	rm -rf .vpkg build *.ll *.o
	find . -name '*.inc' -delete
