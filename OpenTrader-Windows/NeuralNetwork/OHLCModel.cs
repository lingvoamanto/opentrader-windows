using System.Collections.Generic;
using System.Linq;
using System.Windows.Media.Effects;
using Accord.IO;
using Microsoft.VisualBasic.Devices;
using OpenTrader.Indicators;
using Newtonsoft.Json;
using System.IO;
using System.Windows.Markup;
using System;
using OpenTrader.Data;

namespace OpenTrader.NeuralNetwork
{
    public class OHLCMOdel : Model
    {
        public override string Name 
        { 
            get { return "OHLCModel";} 
            set { } 
        }


        Dictionary<string, INeuron> neuronDictionary = new();


        class NeuronJson
        {
            public string Id { get; set; }
            public double Bias { get; set; }
            public List<SynapseJson> Synapses { get; set; }
        }

        public class SynapseJson
        {
            public double Weight { get; set; }
            public double PreviousWeight { get; set; }
            // public double Bias { get; set; }

            public string FromNeuron { get; set; }

            public string ToNeuron { get; set; }
        }

        SimpleNeuralNetwork model = Create();

        public static SimpleNeuralNetwork Create()
        {
            return new NetworkBuilder(150)
                .AddRectifiedHidden(11)
                .AddRectifiedHidden(2)
                .AddSigmoidOutput()
                .Build();
        }

        void SerialiseNetwork()
        {
            var jsonLayers = new List<List<NeuronJson>>();

            foreach (var layer in model._layers)
            {
                var jsonLayer = new List<NeuronJson>();

                foreach (Neuron neuron in layer.Neurons)
                {
                    var jsonNeuron = new NeuronJson
                    {
                        Id = neuron.Id.ToString(),
                        Bias = neuron.Bias,
                        Synapses = neuron.Inputs.Select(s =>
                        {
                            var synapse = s as Synapse;
                            return new SynapseJson
                            {
                                Weight = synapse.Weight,
                                PreviousWeight = synapse.PreviousWeight,
                                // Bias = synapse.Bias,
                                FromNeuron = synapse.FromNeuron.Id.ToString(),
                                ToNeuron = synapse.ToNeuron.Id.ToString()
                            };
                        }).ToList()
                    };

                    jsonLayer.Add(jsonNeuron);
                }

                jsonLayers.Add(jsonLayer);
            }

            Json = JsonConvert.SerializeObject(jsonLayers, Formatting.Indented);
        }

        virtual public void DeserialiseNetwork()
        {
            neuronDictionary.Clear();
            var jsonLayers = JsonConvert.DeserializeObject<List<List<NeuronJson>>>(Json);
            int layerIndex = 0;


            foreach (NeuralLayer neuralLayer in model._layers)
            {
                var jsonLayer = jsonLayers[layerIndex];
                int neuronIndex = 0;

                foreach (Neuron neuron in neuralLayer.Neurons)
                {
                    var jsonNeuron = jsonLayer[neuronIndex];
                    neuron.Bias = jsonNeuron.Bias;
                    neuron.Id = new Guid(jsonNeuron.Id);
                    neuronDictionary[jsonNeuron.Id] = neuron;

                    for (int synapseIndex = 0; synapseIndex < neuron.Inputs.Count; synapseIndex++)
                    {
                        var jsonSynapse = jsonNeuron.Synapses[synapseIndex];
                        var synapse = neuron.Inputs[synapseIndex];

                        synapse.Weight = jsonSynapse.Weight;
                        synapse.PreviousWeight = jsonSynapse.PreviousWeight;
                        // synapse.Bias = jsonSynapse.Bias;
                    }

                    neuronIndex++;
                }

                layerIndex++;
            }


            layerIndex = 0;

            foreach (NeuralLayer neuralLayer in model._layers)
            {
                var jsonLayer = jsonLayers[layerIndex];
                int neuronIndex = 0;

                foreach (Neuron neuron in neuralLayer.Neurons)
                {
                    var jsonNeuron = jsonLayer[neuronIndex];

                    for (int synapseIndex = 0; synapseIndex < neuron.Inputs.Count; synapseIndex++)
                    {
                        var jsonSynapse = jsonNeuron.Synapses[synapseIndex];
                        var synapse = neuron.Inputs[synapseIndex];

                        (synapse as Synapse).FromNeuron = neuronDictionary[jsonSynapse.FromNeuron];
                        (synapse as Synapse).ToNeuron = neuronDictionary[jsonSynapse.ToNeuron];
                    }

                    neuronIndex++;
                }

                layerIndex++;
            }
        }


        public void Train(DataSeries open, DataSeries high, DataSeries low, DataSeries close, DataSeries openNZ50, DataSeries highNZ50, DataSeries lowNZ50, DataSeries closeNZ50)
        {
            int windowSize = 30;
            int lookAheadWindowSize = 30;
            int count = close.Count - windowSize;
            var longSMA = SMA.Series(close, 399);
            var shortSMA = SMA.Series(close, 41);
            var smaDelta = shortSMA - longSMA;

            var minSeries = PeriodLow.Series(close, 365);
            var maxSeries = PeriodHigh.Series(close, 365);
            var lookAhead = LookAhead.Series(close, windowSize);
            var diffSeries = maxSeries - minSeries;

            var normalOpen = (open - minSeries) / diffSeries;
            var normalHigh = (high - minSeries) / diffSeries;
            var normalLow = (low - minSeries) / diffSeries;
            var normalClose = (close - minSeries) / diffSeries;
            var normalLookAhead = (lookAhead - minSeries) / diffSeries;
            var netProfit = (lookAhead - close) / close;

            var inputMatrix = new List<double[]>();
            var labels = new List<double[]>();

            for (int i = 399; i < count; i++)
            {
                double[] input = new double[windowSize * 5];
                for (int j = 0; j < windowSize; j++)
                {
                    int index = i - windowSize + 1 + j;
                    input[j * 5 + 0] = normalOpen[index];
                    input[j * 5 + 1] = normalHigh[index];
                    input[j * 5 + 2] = normalLow[index];
                    input[j * 5 + 3] = normalClose[index];
                    input[j * 5 + 4] = smaDelta[index];
                }

                inputMatrix.Add(input);

                double label = netProfit[i+ lookAheadWindowSize] > 0.15 ? 1.0 : 0.0;
                labels.Add(new double[] { label });
            }



            model.PushExpectedValues(labels.ToArray());
            model.Train(inputMatrix.ToArray(), numberOfEpochs: count-399);
        }

        public double Predict(DataSeries open, DataSeries high, DataSeries low, DataSeries close, int todayIndex)
        {
            int windowSize = 30;
            var minSeries = PeriodLow.Series(close, 365);
            var maxSeries = PeriodHigh.Series(close, 365);
            var diffSeries = maxSeries - minSeries;
            var longSMA = SMA.Series(close, 399);
            var shortSMA = SMA.Series(close, 41);
            var smaDelta = shortSMA - longSMA;
            var normalOpen = (open - minSeries) / diffSeries;
            var normalHigh = (high - minSeries) / diffSeries;
            var normalLow = (low - minSeries) / diffSeries;
            var normalClose = (close - minSeries) / diffSeries;

            double[] input = new double[windowSize * 5];
            for (int j = 0; j < windowSize; j++)
            {
                int index = todayIndex - windowSize + 1 + j;
                input[j * 5 + 0] = normalOpen[index];
                input[j * 5 + 1] = normalHigh[index];
                input[j * 5 + 2] = normalLow[index];
                input[j * 5 + 3] = normalClose[index];
                input[j * 5 + 4] = smaDelta[index];
            }

            model.PushInputValues(input);
            var outputs = model.GetOutput();
            return outputs[0];
        }
    }
}
